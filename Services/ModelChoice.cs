using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace ObjectDetectTrackApp.Services;

internal static class ModelChoice
{
    internal static bool CanChange(bool loading,bool exporting,bool uiPlaying,bool pumpPlaying)
        => !loading && !exporting && !uiPlaying && !pumpPlaying;
    internal readonly record struct Choice(string? Path,bool SegFallback);
    internal static Choice Find(IEnumerable<string> paths,bool masks)
    {
        var all=paths.Where(p=>string.Equals(System.IO.Path.GetExtension(p),".onnx",StringComparison.OrdinalIgnoreCase)).ToArray();
        bool Seg(string p)=>System.IO.Path.GetFileName(p).Contains("seg",StringComparison.OrdinalIgnoreCase);
        int Rank(string p) {
            var n=System.IO.Path.GetFileName(p).ToLowerInvariant();
            if(n==(masks?"yolov8n-seg.onnx":"yolov8n.onnx"))return 0;
            if(n.Contains("yolov8"))return 1;
            if(n.Contains("yolo11"))return 2;
            if(n.Contains("yolov5"))return 3;
            return 4;
        }
        string? Pick(IEnumerable<string> p)=>p.OrderBy(Rank).ThenBy(p=>System.IO.Path.GetFileName(p),StringComparer.OrdinalIgnoreCase).ThenBy(p=>p,StringComparer.Ordinal).FirstOrDefault();
        var preferred=Pick(all.Where(p=>Seg(p)==masks));
        if(preferred!=null)return new(preferred,false);
        return masks ? new(null,false) : new(Pick(all.Where(Seg)),true);
    }
}
