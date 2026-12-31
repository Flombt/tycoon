#if TYCOON_PLAY
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Purchasing;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;

namespace Tycoon.Commerce
{
    // One instance per game. Unity owns the lifetime, including retry and disposal of outstanding requests.
    public sealed class PlayCommerce : IStoreServices
    {
        [Serializable] sealed class Settings { public string verificationUrl, rewardedUnit; }
        [Serializable] sealed class Request { public string product, token; }
        [Serializable] sealed class Response { public string product, grant; public bool delivered; }
        static readonly string[] Placements = { "event_cash", "event_coach", "return_double" };
        readonly Func<string,string,bool> publish;
        readonly Settings config;
        readonly ConcurrentQueue<Action> inbox = new ConcurrentQueue<Action>();
        readonly Dictionary<string,Product> catalog = new Dictionary<string,Product>();
        readonly Dictionary<string,PendingOrder> outstanding = new Dictionary<string,PendingOrder>();
        readonly Dictionary<string,float> retryOrderAt = new Dictionary<string,float>();
        readonly string account, installation;
        volatile bool disposed;
        bool loading, configured, initializing, connected, connecting, form, allowed;
        int retry;
        float retryAt, reconnectAt, recheckAt, endAt, deadline;
        StoreController store;
        RewardedAd readyAd, playing;
        Action<bool> reward;
        Action<string> purchase;
        bool earned;
        string sku;
        Task validation;
        UnityWebRequest request;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (Application.platform != RuntimePlatform.Android || Application.isEditor) return;
            var file = Resources.Load<TextAsset>("TycoonPlay");
            if (file == null) return;
            var cfg = JsonUtility.FromJson<Settings>(file.text);
            if (cfg == null) return;
            StoreServices.Connect = deliver => new PlayCommerce(cfg,deliver);
        }

        static string Hash(string value)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-","").ToLowerInvariant();
        }

        PlayCommerce(Settings cfg, Func<string,string,bool> deliver)
        {
            config = cfg;
            publish = deliver;
            if (Uri.TryCreate(config.verificationUrl,UriKind.Absolute,out var uri) && uri.Scheme=="https")
            {
                // A pseudonymous installation, separate from the resettable trial/normal saves.
                const string key = "tycoon.play.installation";
                installation = PlayerPrefs.GetString(key,"");
                if (installation.Length != 64)
                {
                    using var random = RandomNumberGenerator.Create();
                    var bytes = new byte[32];
                    random.GetBytes(bytes);
                    installation = BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
                    PlayerPrefs.SetString(key,installation);
                    PlayerPrefs.Save();
                }
                account = Hash(installation);
                ConnectBilling();
            }
            if (!string.IsNullOrEmpty(config.rewardedUnit)) Consent();
        }

        void Post(Action task) { if (!disposed) inbox.Enqueue(task); }
        static float Now => Time.realtimeSinceStartup;
        public void Poll()
        {
            if (disposed) return;
            for (int i=0;i<32 && inbox.TryDequeue(out var task);i++)
            {
                try { task(); }
                catch (Exception) { FinishAd(false); FinishPurchase("Service indisponible"); }
            }
            if (reward!=null && (endAt>0 && Now>=endAt || Now>=deadline)) FinishAd(endAt>0 && earned);
            if (purchase!=null && Now>=recheckAt) FinishPurchase("Achat en attente");
            if (allowed && configured && !loading && readyAd==null && playing==null && Now>=retryAt) LoadAd();
            if (account!=null && !connected && !connecting && Now>=reconnectAt) ConnectBilling();
            if (connected && outstanding.Count>0 && (validation==null || validation.IsCompleted))
            {
                // A failed receipt waits independently. Other purchases may still be delivered.
                foreach (var entry in outstanding)
                {
                    if (retryOrderAt.TryGetValue(entry.Key, out float due) && Now < due) continue;
                    validation = Verify(entry.Key,entry.Value);
                    break;
                }
            }
        }

        public int Revision { get; private set; }
        public bool CanWatch => !disposed && !form && allowed && reward==null && readyAd!=null && readyAd.CanShowAd();
        public bool PrivacyRequired => !string.IsNullOrEmpty(config.rewardedUnit) &&
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        void Consent()
        {
            form=true;
            ConsentInformation.Update(new ConsentRequestParameters(), error => Post(()=>
            {
                if (error!=null) { AfterConsent(); return; }
                ConsentForm.LoadAndShowConsentFormIfRequired(_=>Post(AfterConsent));
            }));
        }
        void AfterConsent()
        {
            form=false;
            Revision++;
            allowed=ConsentInformation.CanRequestAds();
            if (!allowed || configured || initializing) return;
            initializing=true;
            MobileAds.Initialize(status => Post(()=>
            {
                initializing=false;
                configured=status!=null;
            }));
        }
        public void Privacy()
        {
            if (!PrivacyRequired || form || reward!=null) return;
            form=true;
            allowed=false;
            adEpoch++;
            readyAd?.Destroy(); readyAd=null; loading=false;
            ConsentForm.ShowPrivacyOptionsForm(_=>Post(AfterConsent));
        }
        int adEpoch;
        void LoadAd()
        {
            if (!ConsentInformation.CanRequestAds()) { allowed=false; return; }
            loading=true;
            int seq=++adEpoch;
            RewardedAd.Load(config.rewardedUnit,new AdRequest(),(ad,error)=>
            {
                if (disposed) { ad?.Destroy(); return; }
                Post(()=>
                {
                    if (seq!=adEpoch || !allowed) { ad?.Destroy(); return; }
                    loading=false;
                    if (error!=null || ad==null)
                    {
                        ad?.Destroy();
                        retryAt=Now+Math.Min(120,5*(1<<Math.Min(retry++,5)));
                        return;
                    }
                    retry=0;
                    readyAd=ad;
                });
            });
        }
        public void ShowReward(string placement,Action<bool> completed)
        {
            if (Array.IndexOf(Placements,placement)<0 || !CanWatch || !ConsentInformation.CanRequestAds())
            { completed(false); return; }
            var ad=readyAd;
            readyAd=null;
            playing=ad;
            earned=false;
            endAt=0;
            deadline=Now+180;
            reward=completed;
            // Mediation can deliver reward and close in either order. Closing alone never grants anything.
            ad.OnAdFullScreenContentFailed += _=>Post(()=> { if (playing==ad) FinishAd(false); });
            ad.OnAdFullScreenContentClosed += ()=>Post(()=>
            {
                if (playing!=ad) return;
                if (earned) FinishAd(true); else endAt=Now+3;
            });
            try
            {
                ad.Show(_=>Post(()=>
                {
                    if (playing!=ad) return;
                    earned=true;
                    if (endAt>0) FinishAd(true);
                }));
            }
            catch (Exception) { FinishAd(false); }
        }
        void FinishAd(bool grant)
        {
            var cb=reward;
            reward=null;
            var ad=playing; playing=null;
            ad?.Destroy();
            cb?.Invoke(grant);
        }

        async void ConnectBilling()
        {
            if (disposed || connecting || connected) return;
            connecting=true;
            try
            {
                if (store==null)
                {
                    store=UnityIAPServices.StoreController();
                    store.OnProductsFetched+=Products;
                    store.OnProductsFetchFailed+=CatalogError;
                    store.OnStoreDisconnected+=Lost;
                    store.OnPurchasePending+=Pending;
                    store.OnPurchaseFailed+=Failed;
                    store.OnPurchaseDeferred+=Deferred;
                    store.OnPurchasesFetched+=Restored;
                    store.OnPurchasesFetchFailed+=FetchFailed;
                    store.ProcessPendingOrdersOnPurchasesFetched(false);
                }
                await store.Connect();
                if (disposed) return;
                var google=store.GooglePlayStoreExtendedService;
                if (google==null) return;
                google.SetObfuscatedAccountId(account);
                connected=true;
                var definitions=new List<ProductDefinition>();
                foreach (var pack in GuestWallet.Packs) definitions.Add(new ProductDefinition(pack.Id,ProductType.Consumable));
                store.FetchProducts(definitions);
            }
            catch (Exception) { connected=false; }
            finally { connecting=false; reconnectAt=Now+60; }
        }
        void Products(List<Product> products)
        {
            if (disposed) return;
            catalog.Clear();
            Revision++;
            foreach (var p in products)
                if (p.availableToPurchase && p.metadata!=null) catalog[p.definition.id]=p;
            store.FetchPurchases();
        }
        void Lost(StoreConnectionFailureDescription _) { connected=false; catalog.Clear(); Revision++; reconnectAt=Now+30; FinishPurchase("Achat en attente"); }
        void CatalogError(ProductFetchFailed _) { connected=false; reconnectAt=Now+60; }
        void Failed(FailedOrder _) => FinishPurchase("Achat non effectué");
        void Deferred(DeferredOrder _) => FinishPurchase("Achat en attente");
        void FetchFailed(PurchasesFetchFailureDescription _) { connected=false; reconnectAt=Now+60; }
        void Restored(Orders orders) { foreach (var order in orders.PendingOrders) Pending(order); }
        public string Price(string id) => connected && catalog.TryGetValue(id,out var p) ? p.metadata.localizedPriceString : null;
        public void Purchase(string product,Action<string> callback)
        {
            if (disposed || purchase!=null || Price(product)==null) { callback("Achat indisponible"); return; }
            purchase=callback;
            sku=product;
            recheckAt=Now+120;
            try { store.PurchaseProduct(catalog[product]); }
            catch (Exception) { FinishPurchase("Achat indisponible"); }
        }
        void FinishPurchase(string status)
        {
            var callback=purchase;
            purchase=null;
            sku=null;
            callback?.Invoke(status);
        }
        void Pending(PendingOrder order)
        {
            if (disposed) return;
            string token=order.Info.Google?.PurchaseToken;
            var lines=order.CartOrdered.Items();
            if (string.IsNullOrEmpty(token) || lines.Count!=1 || lines[0].Quantity!=1)
            { FinishPurchase("Achat à vérifier"); return; }
            outstanding[token]=order;
        }
        async Task<Response> Send(string route,string id,string token)
        {
            var requestData=JsonUtility.ToJson(new Request {product=id,token=token});
            using var call=new UnityWebRequest(config.verificationUrl.TrimEnd('/')+route,"POST");
            call.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(requestData));
            call.downloadHandler=new DownloadHandlerBuffer();
            call.SetRequestHeader("Content-Type","application/json");
            call.SetRequestHeader("Authorization","Bearer "+installation);
            call.timeout=15;
            call.redirectLimit=0;
            request=call;
            try
            {
                await call.SendWebRequest();
                if (disposed || call.result!=UnityWebRequest.Result.Success) return null;
                var reply=JsonUtility.FromJson<Response>(call.downloadHandler.text);
                return reply!=null && reply.product==id && reply.grant==Hash(token) ? reply : null;
            }
            finally { if (request==call) request=null; }
        }
        async Task Verify(string key,PendingOrder order)
        {
            string item=order.CartOrdered.Items()[0].Product.definition.id;
            try
            {
                var response=await Send("/verify",item,key);
                if (response==null || disposed) return;
                if (!response.delivered)
                {
                    if (!publish(item,response.grant)) return;
                    var done=await Send("/complete",item,key);
                    if (done==null || !done.delivered || disposed) return;
                }
                store.ConfirmPurchase(order);
                outstanding.Remove(key);
                retryOrderAt.Remove(key);
                if (sku==item) FinishPurchase("Achat confirmé");
            }
            catch (Exception) { /* Remains pending and can be restored by the store. */ }
            finally
            {
                if (!disposed && outstanding.ContainsKey(key))
                {
                    retryOrderAt[key]=Now+30;
                    if (sku==item) FinishPurchase("Achat en attente");
                }
            }
        }
        public void Dispose()
        {
            disposed=true;
            request?.Abort();
            readyAd?.Destroy();
            playing?.Destroy();
            if (store==null) return;
            store.OnProductsFetched-=Products;
            store.OnProductsFetchFailed-=CatalogError;
            store.OnStoreDisconnected-=Lost;
            store.OnPurchasePending-=Pending;
            store.OnPurchaseFailed-=Failed;
            store.OnPurchaseDeferred-=Deferred;
            store.OnPurchasesFetched-=Restored;
            store.OnPurchasesFetchFailed-=FetchFailed;
        }
    }
}
#endif
