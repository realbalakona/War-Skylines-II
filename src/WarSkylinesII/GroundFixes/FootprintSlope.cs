using System;
namespace GroundInvasion
{
 // Fix44: nine footprint heights (centre + eight rim points at 45 degree steps,
 // rim point i at angle i*45 degrees, X=cos, Z=sin). Allocation-free value type so
 // the cooperative sampler can keep it as an enumerator field.
 public struct FootprintHeights
 {
  public float Centre,E0,E1,E2,E3,E4,E5,E6,E7;
  public float this[int i]
  {
   get{switch(i){case 0:return E0;case 1:return E1;case 2:return E2;case 3:return E3;case 4:return E4;case 5:return E5;case 6:return E6;case 7:return E7;default:throw new ArgumentOutOfRangeException("i");}}
   set{switch(i){case 0:E0=value;break;case 1:E1=value;break;case 2:E2=value;break;case 3:E3=value;break;case 4:E4=value;break;case 5:E5=value;break;case 6:E6=value;break;case 7:E7=value;break;default:throw new ArgumentOutOfRangeException("i");}}
  }
 }

 // Least-squares plane through the nine footprint heights. The slope is the plane's
 // slope; terrain normals are no longer used, so per-vertex normal noise cannot reject
 // an otherwise driveable footprint. A cliff/step is detected from the plane residuals.
 public static class FootprintSlope
 {
  // A pure per-point 1.0 m residual would let a 2 m step through (a step's residual is
  // only about a third of its height). Least-squares residuals sum to zero, so the
  // max-min spread is >= every individual |residual|: it keeps the "deviation > 1 m"
  // rule and also rejects a 2 m step wherever it crosses the footprint.
  public const float StepTolerance=1f;
  // Reported slope for a stepped footprint; any configured limit (<= 60) rejects it.
  public const float SteppedSlope=90f;
  static readonly float[] Cos=new float[8],Sin=new float[8];
  static FootprintSlope(){for(int i=0;i<8;i++){Cos[i]=(float)Math.Cos(i*Math.PI/4);Sin[i]=(float)Math.Sin(i*Math.PI/4);}}
  public static float PlaneSlope(ref FootprintHeights h,float radius,out float residualSpread)
  {
   double r=Math.Max(.1f,radius),sum=h.Centre,sx=0,sz=0;
   for(int i=0;i<8;i++){float e=h[i];sum+=e;sx+=Cos[i]*e;sz+=Sin[i]*e;}
   // Symmetric samples: sum(x)=sum(z)=sum(xz)=0, sum(x^2)=sum(z^2)=4r^2.
   double a=sum/9,b=sx/(4*r),c=sz/(4*r);
   double low=h.Centre-a,high=low;
   for(int i=0;i<8;i++){double res=h[i]-(a+b*r*Cos[i]+c*r*Sin[i]);if(res<low)low=res;if(res>high)high=res;}
   residualSpread=(float)(high-low);
   return (float)(Math.Atan(Math.Sqrt(b*b+c*c))*180/Math.PI);
  }
  // Slope used by passability: plane slope, or SteppedSlope when the footprint is broken.
  public static float Evaluate(ref FootprintHeights h,float radius,out bool stepped)
  {
   float spread;float slope=PlaneSlope(ref h,radius,out spread);
   stepped=!(spread<=StepTolerance);
   return stepped?SteppedSlope:slope;
  }
  public static float Evaluate(float centre,float[] rim,float radius,out bool stepped)
  {
   if(rim==null||rim.Length!=8)throw new ArgumentException("Eight rim heights required","rim");
   var h=new FootprintHeights{Centre=centre};for(int i=0;i<8;i++)h[i]=rim[i];
   return Evaluate(ref h,radius,out stepped);
  }
 }

 // Fix44 road snapshot limits for spawn planning (exposed for offline checks).
 public static class SpawnRoadLimits
 {
  public const float SampleSpacing=16f;
  public const int MinimumSteps=2,MaximumSteps=128,MaximumRoads=20000,MaximumPointSamples=50000,MaximumNodes=50000;
  public const float MinimumHalfWidth=3f,MaximumHalfWidth=50f;
  public const float RoadSearchRadius=1000f;
  public const int RoadExpansionsPerApproach=8000;
  public static int Steps(float length){if(float.IsNaN(length)||length<=0)return MinimumSteps;return Math.Max(MinimumSteps,Math.Min(MaximumSteps,(int)Math.Ceiling(length/SampleSpacing)));}
  public static bool Eligible(float halfWidth){return halfWidth>=MinimumHalfWidth&&halfWidth<=MaximumHalfWidth;}
 }
}
