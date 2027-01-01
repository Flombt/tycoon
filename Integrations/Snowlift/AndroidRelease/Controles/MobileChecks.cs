using System;
using System.IO;
using Snowlift;
class MobileChecks {
 static int ok;
 static void Check(bool possible,string name) { if(!possible) throw new Exception(name); ok++; }
 static void Main() {
  int[] requests={30,60,0,-100,144}, fps={30,60,60,60,60};
  for(int i=0;i<requests.Length;i++) Check(new MobileDisplayOptions(requests[i],2,false,false).EffectiveFrameRate==fps[i],"FPS "+requests[i]);
  int[] quals={0,1,2,-1,999}, expected={0,1,2,2,2}, aa={0,2,4,4,4}, dist={60,115,175,175,175};
  for(int i=0;i<quals.Length;i++){var v=new MobileDisplayOptions(60,quals[i],false,false);Check((int)v.EffectiveQuality==expected[i]&&v.AntiAliasing==aa[i]&&v.ShadowDistance==dist[i],"Quality "+quals[i]);}
  var battery=new MobileDisplayOptions(60,2,true,true);
  Check(battery.FrameRate==60&&battery.Quality==MobileQuality.High&&battery.EffectiveFrameRate==30&&battery.EffectiveQuality==MobileQuality.Economy&&battery.Haptics&&new MobileDisplayOptions(battery.FrameRate,(int)battery.Quality,false,battery.Haptics).EffectiveFrameRate==60,"Battery preserves settings");
  var awake=new MobileDisplayOptions(60,2,false,false,true);
  var sleep=new MobileDisplayOptions(60,2,true,false,true);
  Check(awake.EffectiveKeepScreenAwake,"Screen awake optional");
  Check(sleep.KeepScreenAwake&&!sleep.EffectiveKeepScreenAwake,"Battery overrides screen preference without losing it");
  var defaults=MobileDisplayOptions.Defaults;
  Check(defaults.FrameRate==60&&defaults.Quality==MobileQuality.High&&!defaults.Battery&&!defaults.Haptics&&!defaults.KeepScreenAwake,"Display default reset");
  int exits=0;
  Check(!MobileExitDecision.Confirm(()=>false,()=>exits++)&&exits==0,"Failed save never exits");
  Check(!MobileExitDecision.Confirm(null,()=>exits++)&&exits==0,"Missing save never exits");
  Check(MobileExitDecision.Confirm(()=>true,()=>exits++)&&exits==1,"Successful save permits exit");
  string[] urls={null,"","http://example.test/privacy","https://example.test/privacy","https://localhost/privacy","https://name:secret@example.test/privacy","file:///local/privacy","javascript:alert('x')"};
  for(int i=0;i<urls.Length;i++)Check(SnowliftPublicLinks.ValidUrl(urls[i])==(i==3),"URL "+i);
  string temp=Path.Combine(Path.GetTempPath(),"SnowliftPublicCheck-"+Guid.NewGuid().ToString("N"));
  try {
   using(var archive=new ValleyArchive(temp)) {
    Check(archive.SelectedTrial,"Legacy archive default");
    Check(!archive.ChooseTrialForEdition(true),"Public edition requires career");
    Check(archive.ChooseTrialForEdition(false),"Historical trial behavior preserved");
   }
  } finally { if(Directory.Exists(temp)){foreach(var f in Directory.GetFiles(temp))File.Delete(f); Directory.Delete(temp);} }
  Console.WriteLine("PASS "+ok+" checks (managed logic only, no Unity runtime)");
 }
}
