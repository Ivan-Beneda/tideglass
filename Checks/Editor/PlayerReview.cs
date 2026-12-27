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
        if(t.Current.Turns>0||t.Current.Assisted)
        {
            t.Replay();
            if(t.Current.Turns>0||t.Current.Assisted) t.Replay();
        }
        if((int)t.Page!=c||t.Current.Level!=i||t.Current.Turns!=0) throw new System.Exception("wrong island");
        var original=t.Current.Ports.ToArray();
        t.Suggest();
        t.Suggest();
        if(!t.Forecasting||t.Current.Turns!=0||!t.Current.Ports.SequenceEqual(original))throw new System.Exception("forecast altered board");
        t.CancelForecast();
        if(t.Forecasting||t.Current.Turns!=0||!t.Current.Ports.SequenceEqual(original))throw new System.Exception("forecast dismissal");
        t.Replay();
        if(!t.Current.Assisted) throw new System.Exception("reset confirmation");
        t.Replay();
        if(t.Current.Assisted||t.Current.Turns>0) throw new System.Exception("reset after first hint");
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
t.ToggleAlbum();
if(!t.AlbumOpen||t.AlbumFocus!=11||!t.Description().Contains("12"))throw new System.Exception("garden album");
t.MoveAlbum(1);
if(t.AlbumFocus!=8)throw new System.Exception("album forward wrap");
t.MoveAlbum(3);
t.MoveAlbum(2);
if(t.AlbumFocus!=3)throw new System.Exception("album downward wrap");
t.ToggleBook();
if(t.BookOpen||t.AlbumOpen)throw new System.Exception("album closed");
t.ToggleType();
if(!t.LargeType)throw new System.Exception("large type");
t.ToggleType();
if(t.LargeType)throw new System.Exception("normal type");
t.ShowChart();
t.SwitchPage(SeaChart.Keepers);
t.SailTo(11);
await Task.Yield();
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
