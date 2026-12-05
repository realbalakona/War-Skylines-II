using System;
using System.Numerics;
namespace GroundInvasion
{
 // Fix47 ground fitting. The game's TerrainUtils.SampleHeight "normal" is built in heightmap space (raw
 // 16-bit height steps over one texel), which exaggerates real slopes roughly 50x on a standard map; the
 // old fit applied it directly and also rebuilt the hull's forward axis from it, so vehicles rolled and
 // their heading wandered every tick. This fitter never uses normals: pitch and roll come from the four
 // hull corner heights (track/wheel contacts), yaw is kept exactly, and pose changes are smoothed.
 public static class GroundFit
 {
  public const float MaximumTiltDegrees=35f,RotationBlend=.35f,DescentBlend=.5f;

  // Corner contact points (front-left, front-right, rear-left, rear-right) at the hull's current yaw.
  public static void Corners(Vector3 position,Quaternion rotation,float halfLength,float halfWidth,out Vector3 frontLeft,out Vector3 frontRight,out Vector3 rearLeft,out Vector3 rearRight)
  {
   var forward=Heading(rotation);var right=new Vector3(forward.Z,0,-forward.X);
   frontLeft=position+forward*halfLength-right*halfWidth;frontRight=position+forward*halfLength+right*halfWidth;
   rearLeft=position-forward*halfLength-right*halfWidth;rearRight=position-forward*halfLength+right*halfWidth;
  }

  // Horizontal heading of a hull rotation (falls back to +Z for a degenerate pose).
  public static Vector3 Heading(Quaternion rotation)
  {
   var forward=Vector3.Transform(Vector3.UnitZ,rotation);forward.Y=0;
   if(forward.LengthSquared()<1e-6f)return Vector3.UnitZ;return Vector3.Normalize(forward);
  }

  // Of the candidate surfaces at a contact point, the one nearest the hull keeps a vehicle on its layer
  // (under a bridge or on its deck) without a fixed snap distance.
  public static float NearestLayer(float currentY,float terrain,float? deck){return deck.HasValue&&Math.Abs(deck.Value-currentY)<Math.Abs(terrain-currentY)?deck.Value:terrain;}

  // Target pose from the four contact heights; the result is blended from the current pose.
  public static void Solve(Vector3 position,Quaternion rotation,float halfLength,float halfWidth,
   float frontLeft,float frontRight,float rearLeft,float rearRight,out Vector3 fittedPosition,out Quaternion fittedRotation)
  {
   halfLength=Math.Max(.5f,halfLength);halfWidth=Math.Max(.5f,halfWidth);
   float front=(frontLeft+frontRight)*.5f,rear=(rearLeft+rearRight)*.5f,left=(frontLeft+rearLeft)*.5f,rightSide=(frontRight+rearRight)*.5f;
   float ground=(frontLeft+frontRight+rearLeft+rearRight)*.25f;
   double limit=MaximumTiltDegrees*Math.PI/180;
   double pitch=Math.Max(-limit,Math.Min(limit,Math.Atan2(front-rear,2*halfLength)));
   double roll=Math.Max(-limit,Math.Min(limit,Math.Atan2(rightSide-left,2*halfWidth)));
   // Blend pitch and roll angles (not quaternions), so the heading is rebuilt exactly every tick.
   pitch=PitchDegrees(rotation)*Math.PI/180+(pitch-PitchDegrees(rotation)*Math.PI/180)*RotationBlend;
   roll=RollDegrees(rotation)*Math.PI/180+(roll-RollDegrees(rotation)*Math.PI/180)*RotationBlend;
   var heading=Heading(rotation);var flatRight=new Vector3(heading.Z,0,-heading.X);
   var forward=Vector3.Normalize(heading*(float)Math.Cos(pitch)+Vector3.UnitY*(float)Math.Sin(pitch));
   var right=Vector3.Normalize(flatRight*(float)Math.Cos(roll)+Vector3.UnitY*(float)Math.Sin(roll));
   var up=Vector3.Normalize(Vector3.Cross(forward,right));
   right=Vector3.Normalize(Vector3.Cross(up,forward));
   fittedRotation=Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new Matrix4x4(right.X,right.Y,right.Z,0,up.X,up.Y,up.Z,0,forward.X,forward.Y,forward.Z,0,0,0,0,1)));
   // Never below the ground; settle down onto it smoothly when above.
   float y=position.Y<=ground?ground:position.Y+(ground-position.Y)*DescentBlend;
   if(Math.Abs(y-ground)<.01f)y=ground;
   fittedPosition=new Vector3(position.X,y,position.Z);
  }

  public static float PitchDegrees(Quaternion rotation){var f=Vector3.Transform(Vector3.UnitZ,rotation);return (float)(Math.Asin(Math.Max(-1,Math.Min(1,f.Y)))*180/Math.PI);}
  public static float RollDegrees(Quaternion rotation){var r=Vector3.Transform(Vector3.UnitX,rotation);return (float)(Math.Asin(Math.Max(-1,Math.Min(1,r.Y)))*180/Math.PI);}
  public static float YawDegrees(Quaternion rotation){var h=Heading(rotation);return (float)(Math.Atan2(h.X,h.Z)*180/Math.PI);}
 }
}
