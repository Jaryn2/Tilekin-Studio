#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using Tilekin.Editor;

// Run only in a disposable test project. Run first in a clean project, then after upgrades.
public static class RegressionCheck
{
    public static void Run()
    {
        if(!File.Exists("AllowTilekinQA"))throw new Exception("Use a disposable project");
        int failed=0;
        void Test(string label,Action check)
        {
            try {check();Debug.Log("RC PASS "+label);}
            catch(Exception e){Debug.LogError("RC ERROR "+label+" "+e);failed++;}
        }
        Test("Classic",InstallationCheck.Run);
        Test("Studio",StudioVerification.Verify);
        Test("Workshop",WorkshopVerification.Verify);
        Test("Previews",WorkshopPreviews.Check);
        Test("Rule Tile coverage",RuleTileCheck.Run);
        Test("Locks and timeline",StudioToolsCheck.Run);
        Test("Recovery and motion",ReleaseCheck.Run);
        Test("Ten example scenes",TourCheck.Run);
        if(failed!=0)throw new InvalidOperationException(failed+" RC checks failed.");
        Debug.Log("RC regressions passed");
    }
}
#endif
