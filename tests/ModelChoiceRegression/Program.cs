using ObjectDetectTrackApp.Services;
using System.Globalization;
int n=0;
void Check(bool b){if(!b)throw new Exception("Assertion failed");}
void Test(string name,Action action){action();Console.WriteLine("PASS "+name);n++;}
var both=new[]{"Assets/yolov8n-seg.onnx","Assets/yolov8n.onnx"};
Test("Boxes choose exact base despite seg first",()=>{var q=ModelChoice.Find(both,false);Check(q.Path==both[1]&&!q.SegFallback);});
Test("Masks choose exact seg",()=>{var q=ModelChoice.Find(both,true);Check(q.Path==both[0]&&!q.SegFallback);});
Test("Enumeration order never chooses seg for boxes",()=>{foreach(var p in new[]{both,both.Reverse().ToArray()})Check(ModelChoice.Find(p,false).Path==both[1]);});
Test("Missing seg does not silently render detector masks",()=>Check(ModelChoice.Find(new[]{both[1]},true).Path==null));
Test("Only seg is explicit boxes fallback",()=>{var q=ModelChoice.Find(new[]{both[0]},false);Check(q.Path==both[0]&&q.SegFallback);});
Test("Empty directory yields no model",()=>Check(ModelChoice.Find(Array.Empty<string>(),false).Path==null));
Test("Non-ONNX files ignored",()=>Check(ModelChoice.Find(new[]{"yolov8n.onnx.bak","notes.txt"},false).Path==null));
Test("Case insensitive names and extension",()=>Check(ModelChoice.Find(new[]{"YOLOV8N-SEG.ONNX","YOLOV8N.ONNX"},false).Path=="YOLOV8N.ONNX"));
Test("Known base priority ahead of other detector families",()=>Check(ModelChoice.Find(new[]{"yolo11n.onnx","yolov5n.onnx","yolov8m.onnx"},false).Path=="yolov8m.onnx"));
Test("Exact nano wins over alphabetically earlier variant",()=>Check(ModelChoice.Find(new[]{"yolov8m.onnx","yolov8n.onnx"},false).Path=="yolov8n.onnx"));
Test("Exact seg nano wins over other segmentation variants",()=>Check(ModelChoice.Find(new[]{"yolov8m-seg.onnx","yolov8n-seg.onnx"},true).Path=="yolov8n-seg.onnx"));
Test("Arbitrary non-seg ONNX retained as last filename fallback",()=>Check(ModelChoice.Find(new[]{"custom.onnx","yolov8n-seg.onnx"},false).Path=="custom.onnx"));
Test("Seg is not selected merely due to matching yolov8",()=>Check(ModelChoice.Find(new[]{"yolov8n-seg.onnx","yolo11n.onnx"},false).Path=="yolo11n.onnx"));
Test("Culture cannot reverse detector/seg priority",()=>{var old=CultureInfo.CurrentCulture;try{foreach(string c in new[]{"ru-RU","en-US","tr-TR"}){CultureInfo.CurrentCulture=new CultureInfo(c);Check(ModelChoice.Find(both,false).Path==both[1]);}}finally{CultureInfo.CurrentCulture=old;}});
Test("Idle permits change",()=>Check(ModelChoice.CanChange(false,false,false,false)));
Test("Live playback blocks change",()=>Check(!ModelChoice.CanChange(false,false,true,true)));
Test("Paused pump remains protected even if UI reports not playing",()=>Check(!ModelChoice.CanChange(false,false,false,true)));
Test("Export blocks change",()=>Check(!ModelChoice.CanChange(false,true,false,false)));
Test("Loading blocks second change",()=>Check(!ModelChoice.CanChange(true,false,false,false)));
Test("Stale UI playing flag also blocks change",()=>Check(!ModelChoice.CanChange(false,false,true,false)));
Console.WriteLine($"TOTAL {n}/{n} PASS");
