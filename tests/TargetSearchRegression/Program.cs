using ObjectDetectTrackApp.Services;
using ObjectDetectTrackApp.Models;
using static ObjectDetectTrackApp.Services.SelectionLogic;
int passed=0;
void Check(bool ok){if(!ok)throw new Exception("Assertion failed");}
void Test(string name,Action a){a();Console.WriteLine("PASS "+name);passed++;}
SelectionItem Item(int x=3000,int y=1300,int w=100,int h=80) => SelectionItem.From(new Detection {
 ClassName="car",X=x,Y=y,Width=w,Height=h,FrameWidth=3840,FrameHeight=2160,FrameIndex=54,SourceSeconds=54/25.0});
var sec=54/25.0;
Test("Small target gets crop with real scale benefit",()=>{var q=TargetSearchPolicy.Propose(Item(),3840,2160,sec)!.Value;Check(q.Region.Width<1920&&q.Region.Height<1080);Check(q.Region.X<=3000&&q.Region.X+q.Region.Width>=3100);});
Test("Large tracked object adds no work",()=>Check(TargetSearchPolicy.Propose(Item(100,100,1000,800),3840,2160,sec)==null));
Test("Short loss still searches",()=>{var i=Item();i.LastMatched=false;Check(TargetSearchPolicy.Propose(i,3840,2160,sec+.8)!=null);});
Test("Old loss cannot extrapolate indefinitely",()=>{var i=Item();i.LastMatched=false;Check(TargetSearchPolicy.Propose(i,3840,2160,sec+1.1)==null);});
Test("Backward time rejects stale anchor",()=>Check(TargetSearchPolicy.Propose(Item(),3840,2160,sec-1)==null));
Test("Unknown time cannot search lost item",()=>{var i=Item();i.LastMatched=false;Check(TargetSearchPolicy.Propose(i,3840,2160,double.NaN)==null);});
Test("Wrong source size rejected",()=>Check(TargetSearchPolicy.Propose(Item(),1920,1080,sec)==null));
Test("Awaiting correction stays manual",()=>{var i=Item();i.State=SelectionState.AwaitingReselection;Check(TargetSearchPolicy.Propose(i,3840,2160,sec)==null);});
Test("Frame boundaries safe",()=>{foreach(var (x,y) in new[]{(0,0),(3740,2080),(0,2080),(3740,0)}){var r=TargetSearchPolicy.Propose(Item(x,y),3840,2160,sec)!.Value.Region;Check(r.X>=0&&r.Y>=0&&r.X+r.Width<=3840&&r.Y+r.Height<=2160);}});
Test("Finite bounded motion",()=>{var i=Item(1000,1000);i.HasVelocity=true;i.VelocityX=1e20;i.VelocityY=double.NaN;var r=TargetSearchPolicy.Propose(i,3840,2160,sec+.1)!.Value.Region;Check(r.X>=0&&r.X+r.Width<=3840);});
Test("Global budget, duplicate suppression and round robin",()=>{var s=new TargetSearchSchedule();var items=new[]{Item(),Item(2000,1000)};Check(s.Plan(true,items,3840,2160,true,54,sec).Single().Key==items[0].Key);Check(s.Plan(true,items,3840,2160,true,54,sec).Length==0);Check(s.Plan(true,items,3840,2160,true,55,sec+.04).Length==0);Check(s.Plan(true,items,3840,2160,true,59,sec+.2).Single().Key==items[1].Key);});
Test("Disabled and empty selection add no work",()=>{var s=new TargetSearchSchedule();Check(s.Plan(false,new[]{Item()},3840,2160,true,54,sec).Length==0);Check(s.Plan(true,Array.Empty<SelectionItem>(),3840,2160,true,54,sec).Length==0);});
Test("Unknown source clock never runs each video frame",()=>Check(new TargetSearchSchedule().Plan(true,new[]{Item()},3840,2160,true,54,double.NaN).Length==0));
Test("Preview can search matched anchor without clock",()=>Check(new TargetSearchSchedule().Plan(true,new[]{Item()},3840,2160,false,54,double.NaN,true).Length==1));
Test("No fabricated detections",()=>Check(TargetSearchPolicy.Merge(new(),Array.Empty<Detection>(),.45f).Count==0));
Test("Full frame observation preserved, duplicates removed",()=>{var d=new Detection{ClassName="car",X=1,Y=1,Width=100,Height=100,Confidence=.5f};var e=new Detection{ClassName="car",X=1,Y=1,Width=100,Height=100,Confidence=.9f};Check(ReferenceEquals(TargetSearchPolicy.Merge(new(){d},new[]{e},.45f).Single(),d));});
Test("Merge class aware",()=>{var a=new Detection{ClassName="car",X=1,Y=1,Width=100,Height=100};var b=new Detection{ClassName="person",X=1,Y=1,Width=100,Height=100};Check(TargetSearchPolicy.Merge(new(){a},new[]{b},.45f).Count==2);});
Test("Crop mapping translates coordinates",()=>{var p=TargetSearchPolicy.Propose(Item(),3840,2160,sec)!.Value;var m=RoiPolicy.MapCrop(new[]{new Detection{ClassName="car",Confidence=.4f,X=20,Y=20,Width=30,Height=30}},p.Region,3840,2160);Check(m.Single().X==p.Region.X+20);});
Test("Crop edge truncation rejected",()=>Check(RoiPolicy.MapCrop(new[]{new Detection{ClassName="car",Confidence=.4f,X=0,Y=20,Width=30,Height=30}},new(100,100,500,500),3840,2160).Count==0));
Test("Export lookahead never consumes anchor action",()=>{var timeline=new SelectionExportTimeline();var i=Item();timeline.Record(54,new[]{i});var r=timeline.Snapshot();Check(r.SearchItems(53).Count==0);Check(r.SearchItems(54).Count==1);Check(r.Items.Count==0);Check(r.Advance(54).Count==1);});
Test("Export lookahead applies removal without mutation",()=>{var t=new SelectionExportTimeline();t.Record(54,new[]{Item()});t.Record(60,Array.Empty<SelectionItem>());var r=t.Snapshot();r.Advance(54);Check(r.SearchItems(60).Count==0&&r.Items.Count==1);});
Test("Planning never mutates selection",()=>{var i=Item();var x=i.X;var c=i.LastConfirmedClock;new TargetSearchSchedule().Plan(true,new[]{i},3840,2160,true,54,sec);Check(i.X==x&&i.LastConfirmedClock==c&&i.LastMatched);});
Test("Diagnostic CSV writes numeric state and rotates",()=>{
 string dir=Path.Combine(Path.GetTempPath(),"GridHound-target-test-"+Guid.NewGuid().ToString("N"));
 try {
  var logger=new TargetSearchDiagnostics(dir);var i=Item();
  logger.Record(54,sec,new[]{i},new(),Array.Empty<TargetSearchPolicy.Proposal>());
  string path=Path.Combine(dir,"target-search.csv");Check(File.ReadAllText(path).Contains("accepted"));
  long len=new FileInfo(path).Length;
  logger.Record(54,sec,new[]{i},new(),Array.Empty<TargetSearchPolicy.Proposal>());Check(new FileInfo(path).Length==len);
  i.LastMatched=false;i.State=SelectionState.TemporarilyLost;
  logger.Record(55,sec+.04,new[]{i},new(),Array.Empty<TargetSearchPolicy.Proposal>());
  Check(File.ReadAllText(path).Contains("unmatched_no_overlapping_candidate"));
  File.WriteAllText(path,new string('x',2*1024*1024+1));logger.Reset();
  logger.Record(56,sec+.08,new[]{i},new(),Array.Empty<TargetSearchPolicy.Proposal>());
  Check(File.Exists(path+".previous")&&new FileInfo(path).Length<2048);
 }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
});
Test("Diagnostic IO errors do not stop analysis",()=>{
 string dir=Path.Combine(Path.GetTempPath(),"GridHound-target-blocked-"+Guid.NewGuid().ToString("N"));
 try {File.WriteAllText(dir,"block");var logger=new TargetSearchDiagnostics(dir);
 logger.Record(54,sec,new[]{Item()},new(),Array.Empty<TargetSearchPolicy.Proposal>());Check(logger.LastError!=null);
 }finally{File.Delete(dir);}
});
Console.WriteLine($"TOTAL {passed}/{passed} PASS");
