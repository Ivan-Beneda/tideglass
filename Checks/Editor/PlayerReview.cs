using System.Reflection;
using System.Threading.Tasks;
using System.Linq;
using Tideglass;
// Run only in isolated Unity Editor Play Mode. This deliberately resets runs.
if (!Application.isEditor || !Application.isBatchMode || !Application.isPlaying)
    throw new System.InvalidOperationException("Run in a disposable batch editor in Play Mode.");
var t=UnityEngine.Object.FindAnyObjectByType<Tidegame>();
if (t.BookOpen) t.ToggleBook();
if (t.Watching) t.StopWatch();
if (t.ChartOpen) t.ShowChart();
if (t.Overhead) t.ToggleView();
t.SetMotion(true);
int completed=0, moves=0, frames=Time.frameCount;
for (int c=0;c<Canals.ChartCount;c++)
{
    t.ShowChart();
    t.SwitchPage((SeaChart)c);
    for(int i=0;i<Canals.LevelCount;i++)
    {
        t.SailTo(i);
        if(t.Current.Turns>0) { t.Replay(); if(t.Current.Turns>0) t.Replay(); }
        if((int)t.Page!=c||t.Current.Level!=i||t.Current.Turns!=0) throw new System.Exception("wrong island");
        t.Suggest();
        t.Turn(t.Current.Hint());
        t.Undo();
        if(t.Current.Turns!=0||!t.Current.Assisted) throw new System.Exception("history");
        for (int j=0;j<160 && !t.Current.Solved;j++) t.Turn(t.Current.Hint());
        if (!t.Current.Solved||t.Current.Par!=t.Current.Turns) throw new System.Exception("reference");
        await Task.Yield();
        var live=t.Current;
        moves+=live.Turns;
        t.StartWatch();
        if(!t.Watching||t.ReplayLength!=live.Turns) throw new System.Exception("viewer open");
        t.StepWatch(true);t.StepWatch(false);
        if(t.Current.Turns!=0)throw new System.Exception("viewer backward");
        for(int j=0;j<t.ReplayLength;j++)t.StepWatch(true);
        if(!t.Current.Solved)throw new System.Exception("viewer solution");
        t.StopWatch();
        if(t.Current!=live||!t.Current.Solved)throw new System.Exception("viewer changed state");
        completed++;
        await Task.Yield();
    }
}
t.ToggleMail();
if(!t.MailOpen||t.Delivery!=11)throw new System.Exception("mail not open");
var flags=Enumerable.Range(1,4).Count(i=>GameObject.Find("Delivery "+i)!=null);
var clips = new string[]{"click","chord","rattle","rush","bubbles","light"}.Select(name=>{
    var clip=(AudioClip)typeof(Tidegame).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(t);
    float[] b=new float[clip.samples];
    if(!clip.GetData(b,0))throw new System.Exception("No PCM");
    float peak=b.Max(x=>Mathf.Abs(x));
    if(peak<=0||peak>=1)throw new System.Exception("Bad amplitude");
    return new{name,peak,samples=b.Length};
}).ToArray();
return new {completed,moves,frames=Time.frameCount-frames,flags,clips,desc=t.Description()};
