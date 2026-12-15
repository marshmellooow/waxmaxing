using System;
using System.Threading.Tasks;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        Task saving;
        double savedAt=-1;
        bool saveError;

        void SaveConfirmed()
        {
            savedAt=Time.realtimeSinceStartupAsDouble;
            saveAt=Time.unscaledTime+30;
            saveError=false;
        }

        void SaveFailed(Exception error)
        {
            saveError=true;
            Say("Speichern fehlgeschlagen. "+error.Message);
            Debug.LogWarning(notice);
        }

        void FinishAutosave()
        {
            if(saving==null) return;
            try
            {
                saving.GetAwaiter().GetResult();
                SaveConfirmed();
            }
            catch(Exception e) { SaveFailed(e); }
            finally { saving=null; }
        }

        void StepAutosave()
        {
            if(saving!=null)
            {
                if(!saving.IsCompleted) return;
                FinishAutosave();
            }
            if(Time.unscaledTime<saveAt || trial || !owner || economy==null || lease==null) return;
            saveAt=Time.unscaledTime+30;
            try
            {
                var path=developerTest?DeveloperSavePath:savePath;
                var accounts=economy.Encode();
                var seed=field.Seed;
                var world=field.Capture();
                var session=currentRun?.Encode();
                saving=Task.Run(()=>GameSave.WriteEncoded(path,accounts,seed,world,session));
            }
            catch(Exception e) { SaveFailed(e); }
        }

        // Trades that can be rolled back, manual saves, departure and shutdown all
        // finish the older write first. An older snapshot can never replace a newer one.
        bool Save()
        {
            if(trial) return true;
            if(!owner || economy==null || lease==null) return false;
            FinishAutosave();
            try
            {
                GameSave.Write(developerTest?DeveloperSavePath:savePath,economy,field.Seed,field.Capture(),currentRun?.Encode());
                SaveConfirmed();
                return true;
            }
            catch(Exception e) { SaveFailed(e); return false; }
        }
    }
}
