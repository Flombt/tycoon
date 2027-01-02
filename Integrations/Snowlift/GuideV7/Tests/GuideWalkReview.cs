#if SNOWLIFT_GUIDE_WALK_REVIEW
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    public sealed partial class StationSimulation
    {
        internal void EmptyGuideReviewWallet() => s.coinsCents=0;
    }

    public sealed partial class StationEntrance
    {
        // Real-time integration recipe: a new disposable NORMAL bank, guide UI,
        // real simulation facts, and the same world gestures as the player.
        void StartGuideWalkReview()
        {
            var bank=Arg("-snowlift-banc");
            if(!audit || bank==null || !bank.StartsWith("guide-v7-qa-",StringComparison.Ordinal) ||
                Arg("-snowlift-guide-review")!="oui" || ArchiveFolder==null || captureDirectory==null ||
                !string.Equals(Path.GetFullPath(ArchiveFolder),Path.GetFullPath(Path.Combine(
                    Path.GetTempPath(),"Snowlift-Recette","v"+StationSave.CurrentVersion,bank)),StringComparison.OrdinalIgnoreCase)) return;
            StartCoroutine(RunGuideWalkReview());
        }

        IEnumerator RunGuideWalkReview()
        {
            var steps=CheckGuideWalk();
            while(true)
            {
                bool more;
                try { more=steps.MoveNext(); }
                catch(Exception e) { Debug.LogError("GUIDE WALK REVIEW FAIL "+e); Application.Quit(2); yield break; }
                if(!more)break;
                yield return steps.Current;
            }
            Debug.Log("GUIDE WALK REVIEW PASS");
            Application.Quit();
        }

        static void WalkAssert(bool condition,string detail)
        {
            if(!condition)throw new InvalidOperationException(detail);
        }

        static bool WalkFinite(Vector3 p)=>float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z);
        static float WalkDistance(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));

        static void CheckWalkRoutes()
        {
            var stops=new[]{GuideAction.Start,GuideAction.Parking,GuideAction.Tickets,
                GuideAction.Upgrade,GuideAction.Lift,GuideAction.Office};
            foreach(var a in stops)foreach(var b in stops)
            {
                var path=WelcomeGuideRoute.Path(a,b);
                var reverse=WelcomeGuideRoute.Path(b,a);
                WalkAssert(path.Length>0&&path.Length==reverse.Length,"liaison manquante "+a+" vers "+b);
                WalkAssert((path[0]-WelcomeGuideRoute.Stop(a)).sqrMagnitude<.0001f&&
                    (path[path.Length-1]-WelcomeGuideRoute.Stop(b)).sqrMagnitude<.0001f,"arrêts mal raccordés");
                for(int i=0;i<path.Length;i++)
                {
                    WalkAssert(WalkFinite(path[i]),"point non fini");
                    WalkAssert((path[i]-reverse[path.Length-1-i]).sqrMagnitude<.0001f,"route inverse divergente");
                }
            }
            Debug.Log("GUIDE WALK REVIEW 36 liaisons et inverses vérifiées");
        }

        IEnumerator CheckGuideWalk()
        {
            CheckWalkRoutes();
            var root=GetComponent<UIDocument>().rootVisualElement;
            var brief=new WaitForSecondsRealtime(.55f);
            bool full=Arg("-snowlift-guide-full")=="oui";
            bool emptyWallet=Arg("-snowlift-guide-solde-zero")=="oui";
            double deadline=Time.realtimeSinceStartupAsDouble+220;
            void Budget(string step)=>WalkAssert(Time.realtimeSinceStartupAsDouble<deadline,
                "timeout "+step+" tick="+simulation.Tick+" actor="+GuideActorPosition+" walking="+GuideWalking+" following="+GuideFollowing);
            HudControl Control(string id)=>root.Q<HudControl>(id);
            bool Ready(string id)
            {
                var c=Control(id);
                return c!=null&&c.Available&&c.resolvedStyle.display!=DisplayStyle.None;
            }
            bool Cue(string word)=>hud.GuideVisible && Ready("guide-action") && Control("guide-action").tooltip?.IndexOf(word,
                StringComparison.OrdinalIgnoreCase)>=0;
            void Touch(string id)
            {
                var c=Control(id);
                WalkAssert(Ready(id)&&hud.ActivateControl(c),"commande UI "+id);
                Debug.Log($"GUIDE WALK REVIEW commande {id} ({c.tooltip}) t{simulation.Tick}");
            }
            void Take(string name)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,name+".png"));
                Debug.Log($"GUIDE WALK REVIEW capture {name} p={GuideActorPosition} marche={GuideWalking} suivi={GuideFollowing}");
            }
            void NoBuy(long spent,string step)=>WalkAssert(simulation.SpentCents==spent,"achat implicite "+step);
            void ClearMap(long spent,string step)
            {
                NoBuy(spent,step);
                WalkAssert(!hud.IsOpen&&hud.Selected==null,"fiche implicite "+step);
            }
            void CheckChrome(string stage)
            {
                WalkAssert(root.Q("guide-passer")==null,"no skip control at "+stage);
                var button=Control("guide-action");
                WalkAssert(button!=null&&button.parent!=null,"primary control at "+stage);
                var rect=button.worldBound;var row=button.parent.worldBound;
                float ratio=rect.width/row.width;
                WalkAssert(ratio>=.62f&&ratio<=.68f&&Mathf.Abs(rect.center.x-row.center.x)<3f&&rect.height>0,
                    "primary centered and compact at "+stage+": ratio="+ratio);
                Debug.Log($"GUIDE WALK REVIEW bouton centré {stage}, largeur {ratio:P0}");
            }
            void CheckPlainSheet(string page)
            {
                WalkAssert(root.Q("guide-fiche")==null&&root.Q("guide-cible-fiche")==null,
                    "no green guide or forced choice in "+page);
                Debug.Log("GUIDE WALK REVIEW fiche sans indication guide : "+page);
            }
            bool Moved(Vector3 p,float w)=>(field.Center-p).sqrMagnitude>.06f||Mathf.Abs(field.Width-w)>.1f;
            void CheckProjected()
            {
                Vector3 p=viewCamera.WorldToViewportPoint(GuideActorPosition+Vector3.up*.9f);
                WalkAssert(WalkFinite(p)&&p.z>0&&p.x>.02f&&p.x<.98f&&p.y>.07f&&p.y<.94f,
                    "Léa hors champ pendant suivi : "+p);
                var card=root.Q<VisualElement>("guide-accueil");
                Vector2 pixel=new Vector2(p.x*Screen.width,(1-p.y)*Screen.height);
                var panel=RuntimePanelUtils.ScreenToPanel(root.panel,pixel);
                WalkAssert(card==null||card.resolvedStyle.display==DisplayStyle.None||!card.worldBound.Contains(panel),
                    "Léa cachée par sa propre carte de dialogue");
            }
            bool Pan()
            {
                var initial=field.Center;
                float w=field.Width;
                for(int y=3;y<=6;y++)for(int x=2;x<=7;x++)
                {
                    var p=new Vector2(Screen.width*x/9f,Screen.height*y/9f);
                    if(hud.BlocksWorld(p))continue;
                    foreach(var delta in new[]{new Vector2(Screen.width*.16f,Screen.height*.10f),
                        new Vector2(-Screen.width*.16f,-Screen.height*.10f)})
                    {
                        BeginWorld(p,-1); MoveWorld(p+delta); EndWorld(p+delta);
                        if(Moved(initial,w))return true;
                    }
                }
                return false;
            }

            while(!hud.GuideVisible){Budget("accueil");yield return null;}
            WalkAssert(!simulation.Unlimited&&!MaximumMode&&!StorageProblem&&!Suspended&&
                simulation.SpentCents==0&&(GuideFlags&3)==0,"carrière vierge isolée");
            yield return new WaitForSecondsRealtime(.32f);
            CheckChrome("accueil");Take("01-Accueil"); yield return brief;
            Touch("guide-action");
            WalkAssert((GuideFlags&1)!=0,"acceptation persistée");
            while(!GuideActorVisible||!GuideFollowing){Budget("Léa et suivi");yield return null;}
            ClearMap(0,"démarrage");
            // La première cible peut se trouver directement au parking. Attendre
            // le premier mouvement réel déclenché par le prochain jalon plutôt
            // qu'imposer un saut de temps ou modifier les faits de simulation.
            while(!GuideWalking){Budget("première marche");yield return null;}
            Vector3 first=GuideActorPosition,prev=first;
            double prevAt=Time.realtimeSinceStartupAsDouble;
            float walked=0, strideTravel=0, walkBlend=0;
            float phase=guideActor.ReviewStridePhase;
            while(walked<.55f)
            {
                Budget("déplacement continu");yield return null;
                var next=GuideActorPosition;
                double t=Time.realtimeSinceStartupAsDouble;
                float step=WalkDistance(prev,next);
                WalkAssert(GuideActorVisible&&WalkFinite(next),"acteur absent ou position invalide");
                // Marge assez large pour la durée réelle d'une frame chargée ;
                // détecte cependant un saut entre bâtiments en mode normal.
                WalkAssert(step<Mathf.Max(1.7f,(float)(t-prevAt)*13f+.25f),"téléportation en marche : "+step);
                walked+=step;prev=next;prevAt=t;
                float newPhase=guideActor.ReviewStridePhase;
                strideTravel+=Mathf.Abs(Mathf.DeltaAngle(phase*360,newPhase*360))/360;
                phase=newPhase;walkBlend=Mathf.Max(walkBlend,guideActor.ReviewWalkBlend);
            }
            WalkAssert(WalkDistance(first,GuideActorPosition)>.2f,"cycle sur place sans cheminement");
            WalkAssert(strideTravel>.08f&&walkBlend>.2f,"glisse : phase de foulée ou articulation figée");
            Debug.Log($"GUIDE WALK REVIEW marche {walked:F2}m foulée {strideTravel:F2} blend {walkBlend:F2}");
            WalkAssert(GuideFollowing,"la caméra suit la marche acceptée");
            CheckProjected();ClearMap(0,"marche");Take("02-Marche");
            yield return new WaitForEndOfFrame();
            WalkAssert(Pan(),"geste carte réel déplace la caméra");
            WalkAssert(!GuideFollowing&&!focusing,"pan annule le suivi et le cadrage");
            Vector3 manual=field.Center;float manualWidth=field.Width;
            yield return brief;
            WalkAssert(!GuideFollowing&&!Moved(manual,manualWidth),"Léa n'impose pas de recadrage après pan");
            ClearMap(0,"pan libre");Take("03-Camera-libre");
            yield return new WaitForEndOfFrame();
            while(!hud.GuideVisible||!Ready("guide-repere")){Budget("repère de reprise");yield return null;}
            Touch("guide-repere");yield return brief;
            WalkAssert(GuideFollowing&&GuideActorVisible,"repère reprend le suivi volontaire");
            CheckProjected();ClearMap(0,"repère");Take("04-Reprise");
            yield return new WaitForEndOfFrame();
            // Second geste réel : le personnage 3D lui-même est une cible,
            // pas seulement son bouton UI. Laisser le marqueur se reprojeter.
            WalkAssert(Pan()&&!GuideFollowing,"second pan avant toucher Léa");
            yield return null;
            var body=(Vector2)viewCamera.WorldToScreenPoint(GuideActorPosition+Vector3.up*.92f);
            WalkAssert(!hud.BlocksWorld(body),"buste de Léa accessible au contact direct");
            BeginWorld(body,-1); EndWorld(body);
            WalkAssert(GuideFollowing,"toucher réel du personnage reprend le suivi");
            ClearMap(0,"toucher Léa");
            yield return brief;CheckProjected();Take("04b-Toucher-Lea");
            yield return new WaitForEndOfFrame();

            // Une vraie fiche guichet pendant l'étape d'observation : le bandeau vert
            // (et tout espace/halo qui lui appartenait) est absent avant la vente.
            while(simulation.Parked==0&&simulation.Arrived==0){Budget("arrivée pour fiche forfaits");yield return null;}
            WalkAssert(simulation.Admitted==0,"forfait pas encore vendu");
            hud.ShowService(Facility.Tickets,StationLayout.GateIndex(0));yield return brief;
            WalkAssert(hud.Selected==Facility.Tickets,"vraie fiche forfaits");
            CheckPlainSheet("forfaits");NoBuy(0,"forfaits");Take("04c-Forfaits-sans-guide");yield return brief;
            hud.Back();yield return brief;
            // La visite peut continuer, sans sélectionner automatiquement une amélioration.
            while(!Cue("piste")||GuideWalking){Budget("arrivée piste école");yield return null;}
            WalkAssert(GuideActorVisible&&simulation.Admitted>0&&
                WalkDistance(GuideActorPosition,WelcomeGuideRoute.Stop(GuideAction.Upgrade))<.5f,"arrivée physique et vrai forfait");
            CheckChrome("améliorations");
            long cost=simulation.Offer(Facility.School,UpgradeAxis.Fare).PriceCents;
            int level=simulation.Level(Facility.School,UpgradeAxis.Fare);
            Take("05-Arrivee-piste");yield return brief;
            Touch("guide-action");yield return brief;
            WalkAssert(hud.Selected==Facility.School&&hud.SelectedAxis==HudServiceInfo.AxisAt(Facility.School,0),"fiche piste normale, axe non imposé");
            WalkAssert(!GuideFollowing,"la fiche reprend la main sur la caméra");
            NoBuy(0,"fiche piste");CheckPlainSheet("piste école");
            WalkAssert(simulation.Level(Facility.School,UpgradeAxis.Fare)==level,"aucun achat à l'ouverture");
            Take("06-Fiche");yield return brief;
            // Ici le test choisit volontairement un axe, comme le joueur le fait.
            Touch("axe-slalom");yield return brief;
            NoBuy(0,"consultation du slalom");
            Touch("axe-tarif");yield return brief;
            WalkAssert(hud.SelectedAxis==UpgradeAxis.Fare,"niveau librement choisi");
            CheckPlainSheet("niveau");NoBuy(0,"choix d'axe");
            Touch("ameliorer");yield return brief;
            WalkAssert(simulation.Upgraded&&simulation.Level(Facility.School,UpgradeAxis.Fare)==level+1&&
                simulation.SpentCents==cost,"achat manuel unique");
            CheckPlainSheet("niveau après achat");
            var second=simulation.Offer(Facility.School,UpgradeAxis.Fare);
            WalkAssert(second.CanBuy && second.GuideAidCents==0,"deuxième achat personnel disponible pendant la visite");
            Touch("ameliorer");yield return brief;
            cost+=second.PlayerPriceCents;
            level++;
            WalkAssert(simulation.SpentCents==cost && simulation.Level(Facility.School,UpgradeAxis.Fare)==level+1,
                "deuxième amélioration payée avec les pièces du joueur");
            Take("06b-Deuxieme-achat-personnel");yield return brief;
            hud.Back();
            while(!hud.GuideVisible||!GuideActorVisible){Budget("retour terrain");yield return null;}
            ClearMap(cost,"retour terrain");
            // Activer les mouvements réduits via les vrais réglages, puis
            // revenir sur la carte. Pas de personnage en marche ni capture caméra.
            Touch("reglages");yield return brief;
            WalkAssert(hud.IsOpen&&!GuideFollowing,"réglages prioritaires sur suivi");
            WalkAssert(root.Q("mouvements-reduits")==null && root.Q("guide-reglages")==null,"options retirees des reglages");
            ReducedMotion=true;
            WalkAssert(ReducedMotion,"mouvements réduits activés");
            hud.Back();
            while(!hud.GuideVisible||!GuideActorVisible){Budget("réapparition guide réduit");yield return null;}
            yield return brief;
            while (GuideWalking || guideActor.ReviewWalkBlend>=.001f)
            { Budget("pose fixe en mode réduit");yield return null; }
            WalkAssert(ReducedMotion && GuideActorVisible,"pose fixe en mode réduit");
            while(!Ready("guide-repere")){Budget("repère réduit");yield return null;}
            Touch("guide-repere");
            WalkAssert(!focusing,"recentrage réduit immédiat");
            yield return brief;CheckProjected();ClearMap(cost,"suivi réduit");
            Take("07-Mode-reduit");yield return new WaitForEndOfFrame();

            if(full)
            {
                Touch("reglages");yield return brief;
                ReducedMotion=false;
                WalkAssert(!ReducedMotion,"animations restaurées");
                hud.Back();
            }
            if (emptyWallet)
            {
                while(!Cue("Voir les projets") || guideStop!=GuideAction.Lift || !GuideWalkReady)
                { Budget("arrêt au télésiège");yield return null; }
                simulation.EmptyGuideReviewWallet();
                hud.Refresh();
                var aid=simulation.Offer(Facility.Turquoise,UpgradeAxis.Fare);
                WalkAssert(simulation.CoinsCents==0 && simulation.Descents==0 && aid.CanBuy &&
                    aid.GuideAidCents==aid.PriceCents && aid.PlayerPriceCents==0,
                    "aide du télésiège offerte à zéro pièce, avant la première descente");
                Take("07b-Telesiege-solde-zero");
                yield return new WaitForEndOfFrame();
                hud.ShowService(Facility.Turquoise);
                FocusFacility(Facility.Turquoise);
                yield return brief;
                simulation.EmptyGuideReviewWallet();
                hud.Refresh();
                WalkAssert(Ready("ameliorer") && Control("ameliorer").tooltip.Contains("Aide de Léa"),
                    "offre assistée visible dans la fiche avec le débit exact");
                Take("07c-Aide-de-Lea");yield return new WaitForEndOfFrame();
                simulation.EmptyGuideReviewWallet();
                hud.Refresh();
                Touch("ameliorer");yield return brief;
                WalkAssert(simulation.Level(Facility.Turquoise,UpgradeAxis.Fare)==aid.Target &&
                    simulation.Offer(Facility.Turquoise,UpgradeAxis.Fare).GuideAidCents==0,
                    "un seul niveau aidé sur le télésiège");
                NoBuy(cost,"aide ciblée à zéro pièce");
                hud.Back();
                while(!Cue("Voir les projets") || guideStop!=GuideAction.Lift)
                { Budget("retour de la fiche du télésiège");yield return null; }
                simulation.EmptyGuideReviewWallet();
                Touch("guide-action");
                WalkAssert((GuideFlags&WelcomeGuideFlow.LiftVisitedFlag)!=0 && simulation.CoinsCents==0 &&
                    simulation.Descents==0,"départ pour l’office sans achat ni descente");
                var record=ValleyRecord.Capture(simulation,Options(),0);
                record.revision=1;
                record=ValleyFormat.Decode(ValleyFormat.Encode(record),false,out _);
                WalkAssert((record.options.guideFlags&WelcomeGuideFlow.LiftVisitedFlag)!=0 &&
                    record.state.guideAidUsed==simulation.Export().guideAidUsed && record.state.guideAidUsed!=0,
                    "suite de la visite et aide consommée conservées par l’archive Unity");
            }
            while(!Cue("projets")||GuideWalking||guideStop!=GuideAction.Office)
            { Budget("arrivée office");yield return null; }
            WalkAssert((emptyWallet||simulation.Descents>0)&&GuideActorVisible&&
                WalkDistance(GuideActorPosition,WelcomeGuideRoute.Stop(GuideAction.Office))<.5f,"arrivée physique à l’office");
            CheckChrome("projets");
            ClearMap(cost,"office terrain");Take("08-Office-terrain");yield return brief;
            Touch("guide-action");yield return brief;
            WalkAssert(hud.IsOpen&&Control("office-pisteurs")!=null&&Control("office-epiceas")!=null&&
                (GuideFlags&4)!=0,"office réel, indépendance des chantiers");
            WalkAssert(!GuideFollowing,"office reprend la caméra");
            CheckPlainSheet("office du tourisme");
            NoBuy(cost,"office");Take("09-Office");yield return brief;
            hud.Back();
            while(!Cue("Nommer ma station")){Budget("fin visite");yield return null;}
            yield return brief; CheckChrome("fin");
            ClearMap(cost,"fin de la visite avant le nom");
            string originalName=StationName;
            Take("10-Fin-guide");yield return brief;
            Touch("guide-action");yield return brief;
            var nameField=root.Q<TextField>("nom-station");
            WalkAssert(hud.EditingName&&nameField!=null&&nameField.value==originalName&&Ready("valider")&&
                Ready("annuler")&&Control("annuler").tooltip=="Garder le nom",
                "la fin du guide ouvre le nom actuel et permet de le garder");
            const string trialName="Val des Aurores";
            if(emptyWallet)simulation.EmptyGuideReviewWallet();
            nameField.value=trialName;
            if(emptyWallet)
                WalkAssert(simulation.CoinsCents==0&&Ready("valider"),"renommage de fin disponible à zéro pièce");
            Take("11-Nommer-la-station");yield return brief;

            if(emptyWallet)simulation.EmptyGuideReviewWallet();
            Touch(emptyWallet?"valider":"annuler");
            if(emptyWallet)WalkAssert(simulation.CoinsCents==0,"aucun débit du renommage de fin à zéro pièce");
            yield return brief;
            string expectedName=emptyWallet?trialName:originalName;
            int renameUsed=emptyWallet?WelcomeGuideFlow.GuideRenameUsedFlag:0;
            WalkAssert(StationName==expectedName&&(GuideFlags&WelcomeGuideFlow.GuideRenameUsedFlag)==renameUsed,
                "le nom et la gratuité utilisée correspondent à la décision du joueur");
            WalkAssert((GuideFlags&2)!=0&&!hud.GuideVisible&&!GuideActorVisible&&!GuideFollowing&&!simulation.GuideAidEnabled,
                "fin naturelle persiste et retire Léa, commandes caméra et HUD");
            var renameRecord=ValleyRecord.Capture(simulation,Options(),0);
            renameRecord.revision=1;
            renameRecord=ValleyFormat.Decode(ValleyFormat.Encode(renameRecord),false,out _);
            WalkAssert(renameRecord.options.name==expectedName&&(renameRecord.options.guideFlags&2)!=0&&
                (renameRecord.options.guideFlags&WelcomeGuideFlow.GuideRenameUsedFlag)==renameUsed,
                "le nom et les drapeaux de fin du profil survivent à la sérialisation");
            ClearMap(cost,"guide fini");Take("12-Guide-termine");
            yield return brief;
            if(emptyWallet)
            {
                Touch("reglages");yield return brief;
                Touch("renommer");yield return brief;
                simulation.EmptyGuideReviewWallet();
                root.Q<TextField>("nom-station").value="Val du Soleil";
                WalkAssert(simulation.SignPriceCents>0&&!Ready("valider")&&StationName==expectedName,
                    "un autre nom reste payant depuis les réglages");
                NoBuy(cost,"renommage payant dans les réglages");
            }
            Debug.Log($"GUIDE WALK REVIEW t{simulation.Tick} debit={simulation.SpentCents} niveau={level+1}");
        }
    }
}
#endif
