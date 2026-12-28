using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Tilekin.Editor.TilesetExport;

namespace Tilekin.Editor
{
    public sealed partial class StudioWindow
    {
        string[] branches=new string[4];
        int branchSlot,restoreField;
        string branchName="First pass";
        static readonly string[] LockFields={"colors","seed","choice","density","roughness","width","angle","scale","radius","noise","grass","cluster","strength","wear","tint","flip","opacity","brightness","temperature","hue","saturation","contrast"};
        internal static void PreserveLayerLocks(Part original,Part next)
        {
            for(int j=0;j<Values.Length;j++)
                if((original.protectedSettings&(1<<j))!=0||j==0&&original.lockColor)
                    Values[j].SetValue(next,Values[j].GetValue(original));
        }
        static readonly System.Reflection.FieldInfo[] Values=LockFields.Select(n=>typeof(Part).GetField(n)).ToArray();
        void LoadBranches()
        {
            for(int i=0;i<4;i++)
            {
                var path=EditorPrefs.GetString(Pref("branch"+i),"");
                branches[i]=File.Exists(path)?path:null;
            }
            ClearThumbs();
        }
        void SaveBranch()
        {
            string path=Checkpoint(branchName);
            if(path==null)return;
            EditorPrefs.SetString(Pref("branch"+branchSlot),path);LoadBranches();
            branchSlot=(branchSlot+1)%4;
            ShowNotification(new GUIContent("Variation saved in History"));
        }
        void ShuffleWithLocks(int index)
        {
            Checkpoint("Before shuffle");Undo.RegisterCompleteObjectUndo(draft,"Shuffle terrain");
            var rng=new System.Random(Environment.TickCount);
            for(int k=0;k<D.parts.Count;k++)
            {
                if(index>=0&&k!=index)continue;
                var p=D.parts[k];
                var held=Values.Select(v=>v.GetValue(p)).ToArray();
                p.Shuffle(rng);
                for(int i=0;i<Values.Length;i++)
                    if((p.protectedSettings&(1<<i))!=0)Values[i].SetValue(p,held[i]);
            }
            Invalidate();QueueSave();
        }
        void RestoreValue()
        {
            var temp=CreateInstance<StudioDesign>();
            try
            {
                EditorJsonUtility.FromJsonOverwrite(ReadRecord(branches[branchSlot]).studio,temp);
                var p=D.parts[active];
                var from=temp.design.parts.Where(l=>l.type==p.type).Skip(D.parts.Take(active).Count(l=>l.type==p.type)).FirstOrDefault();
                if(from==null)throw new InvalidOperationException("This version has no matching layer.");
                Checkpoint("Before restoring a setting");Undo.RegisterCompleteObjectUndo(draft,"Restore setting");
                var field=Values[restoreField];field.SetValue(p,field.GetValue(from));D.Accept();Invalidate();QueueSave();
            }
            finally{DestroyImmediate(temp);}
        }
        void BranchStage(Rect a)
        {
            StageCaption(a,"Compare variations","Choose a slot to capture or restore. Earlier versions stay in History.");
            float w=(a.width-8)/2,h=(a.height-62)/2;
            for(int i=0;i<4;i++)
            {
                var r=new Rect(a.x+(w+8)*(i%2),a.y+53+(h+8)*(i/2),w,h);
                var path=branches[i];
                if(KeyButton(r,"",branchSlot==i,"Select variation "+(i+1)))branchSlot=i;
                if(path!=null)GUI.DrawTexture(new Rect(r.x+5,r.y+5,r.width-10,r.height-38),Thumb(82000+i,()=>ProjectImage(path)),ScaleMode.ScaleToFit);
                else Label(r,"Empty slot",13,Faint,false,TextAnchor.MiddleCenter);
                Label(new Rect(r.x+9,r.yMax-30,r.width-18,25),(i+1)+"   "+(path==null?"Capture a design":RecordLabel(path)),12,branchSlot==i?Aqua:Chalk,true);
            }
        }
        void BranchOptions()
        {
            branchSlot=Choose("Slot",branchSlot,new[]{"1","2","3","4"});
            branchName=EditorGUILayout.TextField("Version",branchName);
            if(Primary("Save current set in slot "+(branchSlot+1)))Run(SaveBranch);
            bool saved=branches[branchSlot]!=null;
            using(new EditorGUI.DisabledScope(!saved))
            {
                if(Btn("Open a working copy",Height(27))){Run(()=>OpenRecord(branches[branchSlot],true));GUIUtility.ExitGUI();}
                if(Btn("Compare with current set",Height(27))){Run(()=>CompareRecord(branches[branchSlot]));GUIUtility.ExitGUI();}
            }
            Title("Protect settings when shuffling");
            active=Choose("Layer",Mathf.Clamp(active,0,D.parts.Count-1),D.parts.Select((l,i)=>(i+1)+"   "+l.type).ToArray());
            var p=D.parts[active];
            for(int i=0;i<16;i+=2)
            {
                Row();
                for(int j=i;j<i+2;j++)
                {
                    int bit=1<<j;
                    bool was=(p.protectedSettings&bit)!=0;
                    if(GUILayout.Toggle(was,ObjectNames.NicifyVariableName(LockFields[j]))!=was)
                    {p.protectedSettings^=bit;QueueSave();}
                }
                End();
            }
            Note("Checked values stay fixed. A locked layer stays unchanged.");
            if(Btn("Shuffle unlocked values",Height(29)))Run(()=>ShuffleWithLocks(-1));
            Title("Restore one setting");
            restoreField=Choose("Setting",restoreField,LockFields.Select(ObjectNames.NicifyVariableName).ToArray());
            Note("Uses the same layer type and occurrence from the selected slot.");
            using(new EditorGUI.DisabledScope(!saved))
                if(Btn("Restore from slot "+(branchSlot+1),Height(28)))Run(RestoreValue);
        }
    }
}
