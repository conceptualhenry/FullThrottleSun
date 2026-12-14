using FullThrottleSun.Vehicle.Phone;
using UnityEngine;

namespace FullThrottleSun.Vehicle
{
    /// <summary>
    /// During the phone tutorial, cabin controls only work on their matching slide.
    /// After <see cref="PhoneOS.TutorialFinished"/> everything is unlocked.
    /// </summary>
    public static class TutorialActionGate
    {
        public static bool IsTutorialLockActive
        {
            get
            {
                var os = ResolveOS();
                return os != null && !os.TutorialFinished && !os.SkipTutorial;
            }
        }

        public static bool CanSteer => Allowed(PhoneGuidanceHints.PageKind.Steer);
        public static bool CanShift => Allowed(PhoneGuidanceHints.PageKind.Shift);
        public static bool CanUseLights => Allowed(PhoneGuidanceHints.PageKind.Lights);
        public static bool CanHorn => Allowed(PhoneGuidanceHints.PageKind.Horn);

        public static bool CanAdvancePhonePage()
        {
            var hints = PhoneGuidanceHints.Instance;
            return hints == null || hints.CanAdvanceCurrentPage();
        }

        static bool Allowed(PhoneGuidanceHints.PageKind kind)
        {
            if (!IsTutorialLockActive)
                return true;
            var hints = PhoneGuidanceHints.Instance
                        ?? Object.FindAnyObjectByType<PhoneGuidanceHints>(FindObjectsInactive.Include);
            return hints != null && hints.IsActionAllowed(kind);
        }

        static PhoneOS ResolveOS()
        {
            var hints = PhoneGuidanceHints.Instance;
            if (hints != null && hints.OS != null)
                return hints.OS;
            return Object.FindAnyObjectByType<PhoneOS>(FindObjectsInactive.Include);
        }
    }
}
