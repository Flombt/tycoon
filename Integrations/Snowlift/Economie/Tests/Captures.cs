using System;
using System.IO;
using System.Collections;
using UnityEngine;
namespace Snowlift
{
    // Test assembly only. Synthetic station for the milestone images.
    public sealed partial class StationEntrance
    {
        IEnumerator AlpineShots()
        {
            if(captureDirectory==null || string.IsNullOrEmpty(Arg("-snowlift-banc"))) yield break;
            Application.runInBackground=true;
            StartCoroutine(StopReviewAfterDelay());
            yield return new WaitForSecondsRealtime(1.3f);
            string mode=Arg("-alpes");
            bool all=mode=="all";
            IEnumerator Shot(Facility f,string name)
            {
                hud.ShowService(f);
                if(hud.Selected==f) FocusFacility(f);
                yield return new WaitForSecondsRealtime(.77f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,name+".png"));
                Debug.Log($"ALPES {name} {Screen.width}x{Screen.height} {simulation.Tick} {simulation.CoinsCents}");
                yield return new WaitForSecondsRealtime(.14f);
            }
            void Buy(UpgradeAxis axis)
            {
                var offer=simulation.Offer(Facility.Turquoise,axis);
                if(!offer.CanBuy)throw new Exception(offer.Reason);
                simulation.Request(offer);
                simulation.Step(StationSimulation.StepSeconds);
                if(!simulation.LastAccepted) throw new Exception(simulation.LastReason);
            }
            if(mode=="reprise")
            {
                yield return Shot(Facility.Turquoise,"reprise");
                if(simulation.Level(Facility.Turquoise)!=2 || simulation.Level(Facility.Turquoise,UpgradeAxis.Fare)!=50)
                    throw new Exception("Persistance des niveaux");
            }
            else
            {
                yield return Shot(Facility.Turquoise,"Melezes");
                if(mode!="avant")
                {
                    if(all) foreach(var f in new[]{Facility.Tickets,Facility.School,Facility.Rental,Facility.Parking,Facility.Restaurant})
                        yield return Shot(f,"debut-"+f);
                    if(all)
                    {
                        hud.ShowService(Facility.Tickets);
                        hud.SelectAxis(UpgradeAxis.Speed, hud.SelectedGate);
                        FocusFacility(Facility.Tickets);
                        yield return new WaitForSecondsRealtime(.8f);
                        ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,"guichet-temps.png"));
                        yield return new WaitForSecondsRealtime(.3f);
                    }
                    var state=simulation.Export();
                    state.coinsCents=2950000;
                    sessions[profile]=StationSimulation.Restore(state);
                    ActivateProfile();
                    yield return new WaitForSecondsRealtime(.65f);
                    for(int i=1;i<12;i++)Buy(UpgradeAxis.Fare);
                    yield return Shot(Facility.Turquoise,"N12");
                    for(int i=12;i<49;i++)Buy(UpgradeAxis.Fare);
                    yield return Shot(Facility.Turquoise,"N49");
                    Buy(UpgradeAxis.Fare);
                    yield return new WaitForSecondsRealtime(.2f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,"palier.png"));
                    yield return new WaitForSecondsRealtime(.8f);
                    yield return Shot(Facility.Turquoise,"N50");
                    Buy(UpgradeAxis.Primary);
                    Buy(UpgradeAxis.Speed);
                    for(int i=0;i<3000;i++)simulation.Step(StationSimulation.StepSeconds);
                    yield return Shot(Facility.Turquoise,"achete");
                    hud.LargeText=true;
                    yield return Shot(Facility.Turquoise,"texte");
                    hud.LargeText=false;
                    SaveNow("Recette alpine");
                    if(all)
                    {
                        if(!ToggleMaximum())throw new Exception("Maximum");
                        yield return new WaitForSecondsRealtime(.65f);
                        foreach(Facility f in Enum.GetValues(typeof(Facility)))
                            if(f!=Facility.Season)yield return Shot(f,"max-"+f);
                        hud.ShowService(Facility.Sorbiers);
                        hud.RedTab(1);
                        yield return new WaitForSecondsRealtime(.77f);
                        ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,"sorbiers-acces.png"));
                        yield return new WaitForSecondsRealtime(.2f);
                        hud.ShowBusStop();
                        FocusFacility(Facility.Parking);
                        yield return new WaitForSecondsRealtime(.5f);
                        ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,"max-Bus.png"));
                        yield return new WaitForSecondsRealtime(.4f);
                        if(!ToggleMaximum()) throw new Exception("Retour maximum");
                    }
                }
            }
            yield return new WaitForSecondsRealtime(.5f);
            Debug.Log("ALPES TERMINE");
            Application.Quit();
        }
        IEnumerator StopReviewAfterDelay()
        {
            yield return new WaitForSecondsRealtime(78);
            Debug.LogError("ALPES INCOMPLET");
            Application.Quit(2);
        }
    }
}
