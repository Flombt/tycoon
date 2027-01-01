#if SNOWLIFT_BLUE_REVIEW
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    public sealed partial class StationEntrance
    {
        void StartBlueVisualReview()
        {
            var bank=Arg("-snowlift-banc");
            if(!audit || bank==null || !bank.StartsWith("guide-v6-qa-",StringComparison.Ordinal) ||
                Arg("-snowlift-blue-review")!="oui" || ArchiveFolder==null ||
                !string.Equals(Path.GetFullPath(ArchiveFolder),Path.GetFullPath(Path.Combine(
                  Path.GetTempPath(),"Snowlift-Recette",bank)),StringComparison.OrdinalIgnoreCase)) return;
            StartCoroutine(RunBlueVisualReview());
        }
        IEnumerator RunBlueVisualReview()
        {
            var tasks=CheckBlueVisual();
            while(true)
            {
                bool more;
                try { more=tasks.MoveNext(); }
                catch(Exception e) { Debug.LogError("BLUE REVIEW FAIL "+e); Application.Quit(2); yield break; }
                if(!more)break;
                yield return tasks.Current;
            }
            Debug.Log("BLUE REVIEW PASS");
            Application.Quit();
        }
        static void AssertBlue(bool condition,string detail)
        {
            if(!condition) throw new InvalidOperationException(detail);
        }
        static int VisibleGroup(string name)
        {
            int count=0;
            foreach(var group in FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(group.name==name)
                    foreach(var render in group.GetComponentsInChildren<Renderer>(true))
                        if(render.enabled && render.gameObject.activeInHierarchy) count++;
            return count;
        }
        void CheckProjects(int post,int blue,int tow)
        {
            AssertBlue(simulation.Level(Facility.Pisteurs)==post && simulation.Level(Facility.Blue)==blue &&
                simulation.Level(Facility.SpruceTow)==tow,"independent construction levels");
            int p=VisibleGroup("Poste des pisteurs"), t=VisibleGroup("Téléski des Épicéas");
            AssertBlue((p>0)==(post>0) && (t>0)==(tow>0),$"scene geometry post={p} tow={t}");
            Debug.Log($"BLUE REVIEW levels {post}/{blue}/{tow} renderers {p}/{t}");
        }
        IEnumerator CheckBlueVisual()
        {
            var root=GetComponent<UIDocument>().rootVisualElement;
            var brief=new WaitForSecondsRealtime(.6f);
            void Take(string name)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory??ArchiveFolder,name+".png"));
                Debug.Log("BLUE REVIEW capture "+name);
            }
            void Touch(string name)
            {
                var c=root.Q<HudControl>(name);
                AssertBlue(c!=null && hud.ActivateControl(c),"button "+name);
            }
            IEnumerator Complete(Facility project)
            {
                var until=Time.realtimeSinceStartupAsDouble+40;
                while(simulation.ActiveLevel(project)==0)
                {
                    AssertBlue(Time.realtimeSinceStartupAsDouble<until,"construction timeout "+project);
                    yield return null;
                }
                yield return brief;
            }
            IEnumerator Map(string name)
            {
                hud.Back();
                yield return new WaitForSecondsRealtime(4.0f);
                Field.Set(new Vector3(24f,6f,37f),32f);
                yield return brief;
                Take(name);
                yield return brief;
            }
            yield return brief;
            if(!simulation.Unlimited)SwitchProfile();
            yield return brief;
            AssertBlue(simulation.Unlimited && !StorageProblem && !Suspended,"isolated trial");
            CheckProjects(0,0,0);
            hud.ShowOfficeProject(Facility.Pisteurs);
            yield return brief;
            var icons=new System.Collections.Generic.HashSet<string>();
            AssertBlue(HudOfficeOffer.Projects.Length==14,"all 14 projects listed");
            foreach(var f in HudOfficeOffer.Projects)
            {
                var row=root.Q<VisualElement>("projet-"+f);
                var label=row?.Q<Label>(className:"cost");
                var offer=new HudOfficeOffer(simulation,f,Stage);
                var icon=row?.Q<HudIcon>("art-"+ValleyHud.ProjectSymbol(f));
                AssertBlue(icon!=null && icons.Add(icon.name),"distinct project art "+f);
                AssertBlue(label?.text==HudText.Cents(new Balance().PriceCents(f,UpgradeAxis.Primary,0)),"authoritative price "+f);
                AssertBlue(row!=null && label!=null && label.text==offer.Cost && simulation.Offer(f).PriceCents>0 &&
                    !label.text.Contains("Gratuit"),"catalogue price "+f);
                Debug.Log($"BLUE REVIEW catalogue {f}: {label.text} | {offer.Condition}");
            }
            AssertBlue(icons.Contains("art-Coach"),"ski instructors icon");
            AssertBlue(!root.Q<HudControl>("office-epiceas").Available,"tow locked before blue");
            Take("01-Office-premiers-projets"); yield return brief;
            hud.ShowOfficeProject(Facility.Lessons); yield return brief;
            Take("01a-Office-moniteurs"); yield return brief;
            hud.ShowOfficeProject(Facility.Pool); yield return brief;
            Take("01b-Office-grand-domaine"); yield return brief;
            hud.ShowOfficeProject(Facility.Pisteurs); yield return brief;
            Touch("office-pisteurs"); yield return Complete(Facility.Pisteurs);
            CheckProjects(1,0,0); yield return Map("02-Poste-seul");
            hud.ShowOfficeProject(Facility.Blue); yield return brief;
            Touch("office-1"); yield return Complete(Facility.Blue);
            CheckProjects(1,1,0); yield return Map("03-Bleue-sans-teleski");
            hud.ShowOfficeProject(Facility.SpruceTow); yield return brief;
            AssertBlue(root.Q<HudControl>("office-epiceas").Available,"tow enabled after blue");
            Take("04-Office-teleski-disponible"); yield return brief;
            Touch("office-epiceas"); yield return Complete(Facility.SpruceTow);
            CheckProjects(1,1,1); yield return Map("05-Trois-projets");
            AssertBlue(simulation.SpentCents==0,"trial must not debit");
        }
    }
}
#endif
