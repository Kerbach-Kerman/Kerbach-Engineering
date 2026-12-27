// Turns a turret's interior (IVA) with its guns. KSP itself keeps an interior fixed to the part.
// Build: see the toolkit README. Without this plugin the interior still loads, but it always faces the way the turret was built.
using UnityEngine;

[assembly: System.Reflection.AssemblyTitle("KerbachEngineering")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    /// <summary>Goes into an INTERNAL node. Everything that should move hangs under the interior's pivot; it copies the place and direction of a transform of the part.</summary>
    public class KerbachTurretView : InternalModule
    {
        [KSPField] public string pivotName = "TurretPivot";         // in the interior
        [KSPField] public string gunnerName = "Gunner";             // child of the pivot, turned over when the turret sits on top of the aircraft
        [KSPField] public string eyesName = "Eyes";                 // where the kerbal's eyes belong, Z ahead and Y up
        [KSPField] public string outsideName = "pitchTransform";    // in the part

        const float SettleTime = 2f;                                // seconds after boarding in which the seat is adjusted; the kerbal's animation moves the head at first
        Transform pivot, gunner, eyes, outside;
        Quaternion gunnerRest;
        Kerbal seated;
        float seatedAt;
        bool ready, failed;

        void Prepare()
        {
            pivot = internalModel.FindModelTransform(pivotName);
            gunner = internalModel.FindModelTransform(gunnerName);
            eyes = internalModel.FindModelTransform(eyesName);
            outside = part.FindModelTransform(outsideName);
            if (pivot == null || outside == null)
            {
                failed = true;
                Debug.LogWarning("[KerbachEngineering] " + internalModel.internalName + ": the view can't follow the turret, " + (pivot == null ? pivotName : outsideName) + " is missing");
                return;
            }
            if (gunner != null)
            {
                gunnerRest = gunner.localRotation;                  // as built: head towards the aircraft, right for a belly turret
                Transform craft = part.vessel != null ? part.vessel.ReferenceTransform : null;
                if (craft != null && Vector3.Dot(part.transform.up, -craft.forward) > 0.3f)     // the turret points to the aircraft's back
                    gunner.localRotation = gunnerRest * Quaternion.Euler(0f, 0f, 180f);
            }
            ready = true;
        }

        void Update()
        {
            if (failed || !HighLogic.LoadedSceneIsFlight || internalModel == null || part == null) return;
            if (!ready) { Prepare(); if (!ready) return; }
            pivot.position = InternalSpace.WorldToInternal(outside.position);
            pivot.rotation = InternalSpace.WorldToInternal(outside.rotation);
            SeatKerbal();
        }

        void SeatKerbal()
        {
            if (eyes == null || internalModel.seats == null || internalModel.seats.Count == 0) return;
            InternalSeat seat = internalModel.seats[0];
            Kerbal kerbal = seat.kerbalRef;
            if (kerbal != seated) { seated = kerbal; seatedAt = Time.time; }
            if (kerbal == null || kerbal.eyeTransform == null || seat.seatTransform == null || Time.time - seatedAt > SettleTime) return;
            seat.seatTransform.position += eyes.position - kerbal.eyeTransform.position;
        }
    }
}
