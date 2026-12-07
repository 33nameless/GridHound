using System;
using System.Collections.Generic;
using System.Linq;
using ObjectDetectTrackApp.Models;

namespace ObjectDetectTrackApp.Services;

/// <summary>Search proposals, never identity assignments. Seconds are SOURCE time.</summary>
public static class TargetSearchPolicy
{
    public readonly record struct Proposal(Guid Key, int Number, string ClassName, RoiPolicy.Window Region);
    public static Proposal? Propose(SelectionLogic.SelectionItem item, int width, int height, double seconds)
    {
        if(width<64 || height<64 || item.W<=0 || item.H<=0 || item.State==SelectionLogic.SelectionState.AwaitingReselection)
            return null;
        if(item.FrameWidth>0 && item.FrameWidth!=width || item.FrameHeight>0 && item.FrameHeight!=height) return null;
        // Never mix frame-count clocks with seconds; unknown clocks permit current matched anchors only.
        bool timed=double.IsFinite(seconds) && double.IsFinite(item.LastConfirmedClock);
        double gap=timed ? seconds-item.LastConfirmedClock : 0;
        if(gap<0 || gap>1.0 || !timed && !item.LastMatched) return null;
        bool small=(double)item.W/width<.08 || (double)item.H/height<.08;
        if(!small && item.LastMatched) return null;
        double dx=item.HasVelocity && timed && double.IsFinite(item.VelocityX) ? item.VelocityX*Math.Min(gap,.5) : 0;
        double dy=item.HasVelocity && timed && double.IsFinite(item.VelocityY) ? item.VelocityY*Math.Min(gap,.5) : 0;
        // Bound prediction. A search crop cannot be evidence for unlimited extrapolation.
        dx=Math.Clamp(dx,-width*.1,width*.1);dy=Math.Clamp(dy,-height*.1,height*.1);
        double growth=1+Math.Min(gap,1)*.75;
        int w=(int)Math.Min(width,Math.Max(width*.12,item.W*6.0)*growth);
        int h=(int)Math.Min(height,Math.Max(height*.12,item.H*6.0)*growth);
        // Avoid a nearly full-frame extra pass with little scale benefit.
        if((double)w*h>width*(double)height*.65) return null;
        double cx=item.X+item.W/2.0+dx, cy=item.Y+item.H/2.0+dy;
        if(cx<0 || cy<0 || cx>=width || cy>=height) return null;
        int x=Math.Clamp((int)Math.Round(cx-w/2.0),0,width-w);
        int y=Math.Clamp((int)Math.Round(cy-h/2.0),0,height-h);
        return new(item.Key,item.Number,item.ClassName,new(x,y,w,h));
    }

    // Separate from legacy ROI merge: class-aware suppression of extra proposals only.
    // Preserve existing full-frame observations (including masks/appearance geometry).
    public static List<Detection> Merge(List<Detection> full,IEnumerable<Detection> extra,float nms)
    {
        float threshold=float.IsFinite(nms)?Math.Clamp(nms,0,1):.45f;
        var kept=new List<Detection>(full);
        foreach(var d in extra.OrderByDescending(d=>d.Confidence))
            if(!kept.Any(k=>k.ClassName==d.ClassName &&
                SelectionLogic.Iou(k.X,k.Y,k.Width,k.Height,d.X,d.Y,d.Width,d.Height)>threshold)) kept.Add(d);
        return kept;
    }
}

/// <summary>Shared budget: at most ONE target crop per 0.2 source seconds across all S.
/// Round-robin fairness, no observations cached between frames.</summary>
public sealed class TargetSearchSchedule
{
    private readonly RoiSchedule _clock=new();
    private Guid _lastKey;
    public void Reset(){_clock.Reset();_lastKey=Guid.Empty;}
    public TargetSearchPolicy.Proposal[] Plan(bool enabled,IEnumerable<SelectionLogic.SelectionItem> items,
        int width,int height,bool video,int frame,double seconds,bool preview=false)
    {
        if(!enabled){Reset();return Array.Empty<TargetSearchPolicy.Proposal>();}
        var candidates=items.Select(i=>TargetSearchPolicy.Propose(i,width,height,seconds))
            .Where(p=>p.HasValue).Select(p=>p!.Value).OrderBy(p=>p.Number).ToArray();
        if(candidates.Length==0)return Array.Empty<TargetSearchPolicy.Proposal>();
        if(!_clock.Due(true,video,frame,seconds,preview))return Array.Empty<TargetSearchPolicy.Proposal>();
        int previous=Array.FindIndex(candidates,p=>p.Key==_lastKey);
        var chosen=candidates[(previous+1)%candidates.Length];_lastKey=chosen.Key;
        return new[]{chosen};
    }
}
