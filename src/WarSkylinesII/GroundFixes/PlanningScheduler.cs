using System;using System.Collections.Generic;using System.Diagnostics;
namespace GroundInvasion {
 // Main-thread cooperative jobs: one MoveNext must perform one bounded primitive.
 // Does not make an existing synchronous planner incremental by wrapping its call.
 public sealed class PlanningScheduler : IDisposable {
  public sealed class Ticket {internal IEnumerator<int> Work;internal Action Release;internal bool Released;public long Epoch{get;internal set;}public bool Done{get;internal set;}public bool Cancelled{get;internal set;}public Exception Error{get;internal set;}}
  readonly Queue<Ticket> pending=new Queue<Ticket>();readonly Func<long> clock;readonly long frequency;bool disposed;
  public long Epoch{get;private set;}public int LastSteps{get;private set;}public long LastTicks{get;private set;}public long WorstStepTicks{get;private set;}public int Pending{get{return pending.Count;}}
  public PlanningScheduler():this(Stopwatch.GetTimestamp,Stopwatch.Frequency){}
  public PlanningScheduler(Func<long> clock,long frequency){if(clock==null||frequency<=0)throw new ArgumentException();this.clock=clock;this.frequency=frequency;}
  public Ticket Submit(IEnumerator<int> work,Action release=null){if(disposed)throw new ObjectDisposedException("scheduler");if(work==null)throw new ArgumentNullException("work");var t=new Ticket{Work=work,Release=release,Epoch=Epoch};pending.Enqueue(t);return t;}
  void Finish(Ticket t){if(t.Released)return;t.Released=true;try{t.Work.Dispose();}finally{if(t.Release!=null)t.Release();}}
  public void Cancel(Ticket t){if(t==null||t.Done||t.Cancelled)return;t.Cancelled=true;Finish(t);}
  public void Invalidate(){Epoch++;while(pending.Count>0){var t=pending.Dequeue();t.Cancelled=true;Finish(t);}}
  public void Pump(double milliseconds,int maximumSteps){if(disposed)throw new ObjectDisposedException("scheduler");if(double.IsNaN(milliseconds)||double.IsInfinity(milliseconds)||milliseconds<0||maximumSteps<0)throw new ArgumentOutOfRangeException();long start=clock(),budget=(long)(milliseconds*frequency/1000);LastSteps=0;
   try{while(pending.Count>0&&LastSteps<maximumSteps&&clock()-start<budget){var t=pending.Dequeue();if(t.Cancelled||t.Epoch!=Epoch){t.Cancelled=true;Finish(t);continue;}long before=clock();bool more=false;try{more=t.Work.MoveNext();}catch(Exception ex){t.Error=ex;}finally{WorstStepTicks=Math.Max(WorstStepTicks,clock()-before);LastSteps++;}if(t.Error!=null||!more){t.Done=true;Finish(t);}else if(t.Cancelled||t.Epoch!=Epoch){t.Cancelled=true;Finish(t);}else pending.Enqueue(t);}}
   finally{LastTicks=clock()-start;}
  }
  public void Dispose(){if(disposed)return;Invalidate();disposed=true;}
 }
}
