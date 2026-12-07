using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ObjectDetectTrackApp.Models;

namespace ObjectDetectTrackApp.Services;

/// <summary>Opt-in local numeric diagnostics. No image, source path, or identity claims.
/// Two files, each capped around 2 MB. IO failure must not interrupt analysis.</summary>
public sealed class TargetSearchDiagnostics
{
    private readonly object _gate=new();
    private int _lastFrame=-1;
    private double _lastSeconds=double.NaN;
    private readonly Dictionary<Guid,string> _states=new();
    public string? LastError { get; private set; }
    public static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GridHound","Diagnostics","target-search.csv");
    private readonly string _path;
    public TargetSearchDiagnostics(string? directory=null) {
        _path=directory==null ? FilePath : Path.Combine(directory,"target-search.csv");
    }
    public void Reset(){lock(_gate){_lastFrame=-1;_lastSeconds=double.NaN;_states.Clear();}}
    public void Record(int frame,double seconds,IEnumerable<SelectionLogic.SelectionItem> selection,
        List<Detection> candidates,TargetSearchPolicy.Proposal[] proposals)
    {
        lock(_gate) {
            var rows=new List<string>();
            bool interval=!double.IsFinite(_lastSeconds) || !double.IsFinite(seconds) || seconds<_lastSeconds || seconds-_lastSeconds>=1;
            foreach(var s in selection) {
                string reason=s.LastMatched ? "accepted" : candidates.Any(d=>d.ClassName==s.ClassName &&
                    SelectionLogic.Iou(d.X,d.Y,d.Width,d.Height,s.X,s.Y,s.W,s.H)>.05f)
                    ? "unmatched_with_nearby_candidate" : "unmatched_no_overlapping_candidate";
                string state=s.State+":"+reason;
                bool change=!_states.TryGetValue(s.Key,out var old)||old!=state;
                _states[s.Key]=state;
                if(!change && (!interval || frame==_lastFrame))continue;
                rows.Add(string.Join(",",DateTime.UtcNow.ToString("O"),s.Key.ToString("N"),frame.ToString(),
                    seconds.ToString("R",CultureInfo.InvariantCulture),s.Number.ToString(),s.State.ToString(),reason,
                    proposals.Any(p=>p.Key==s.Key)?"1":"0",candidates.Count.ToString()));
            }
            if(rows.Count==0)return;
            _lastFrame=frame;_lastSeconds=seconds;
            try {
                string path=_path;Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                if(File.Exists(path) && new FileInfo(path).Length>2*1024*1024)File.Move(path,path+".previous",true);
                if(!File.Exists(path))File.AppendAllText(path,"utc,selection_key,frame,source_seconds,S,state,observation,target_crop_scheduled,candidates\n");
                File.AppendAllLines(path,rows);LastError=null;
            } catch(Exception ex) {LastError=ex.GetType().Name;}
        }
    }
}
