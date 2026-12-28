using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

[Category("UpgradeFlow")]
[PrebuildSetup(typeof(ErevaleTestEnvironment))]
[PostBuildCleanup(typeof(ErevaleTestEnvironment))]
public class UpgradeFlowTests
{
    private const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    private static MonoBehaviour Find(string type)=>Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(o=>o.GetType().Name==type);
    private static object Read(object obj,string name)=>obj.GetType().GetProperty(name,Flags)?.GetValue(obj)??obj.GetType().GetField(name,Flags).GetValue(obj);
    private static object Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,Flags).Invoke(obj,args);
    private static Type Type(string name)=>Find("GameManager").GetType().Assembly.GetType(name,true);
    [UnitySetUp]public IEnumerator Load(){yield return new VongAmCombatTests().LoadDemo();}
    [UnityTearDown]public IEnumerator RestoreTime(){Time.timeScale=1;ErevaleTestEnvironment.ResetControls();yield return null;}

    [UnityTest]public IEnumerator UpgradeAndPauseCancelShakeAndHoldCameraUntilGameplayResumes()
    {
        var camera=Find("ManualCameraControl");var game=Find("GameManager");var levels=Find("LevelUpManager");
        var shake=ScriptableObject.CreateInstance(Type("CameraShakeData"));shake.GetType().GetField("duration").SetValue(shake,10f);shake.GetType().GetField("magnitude").SetValue(shake,0.5f);
        try
        {
            Call(camera,"RequestShake",shake);yield return null;yield return null;
            Assert.Greater(((Vector3)Read(camera,"currentShakeOffset")).sqrMagnitude,0);
            Call(levels,"QueueChoice",2);Assert.AreEqual("Upgrading",Read(game,"State").ToString());
            yield return null;yield return null;
            Assert.AreEqual(Vector3.zero,Read(camera,"currentShakeOffset"));Assert.AreEqual(0f,Read(camera,"shakeDuration"));
            Vector3 settled=camera.transform.position;Call(camera,"RequestShake",shake);
            for(int i=0;i<5;i++){yield return null;Assert.AreEqual(settled,camera.transform.position);}
            Call(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(o=>o.GetType().Name=="UpgradeUI"),"OnClickUpgrade");
            yield return null;Assert.AreEqual("Playing",Read(game,"State").ToString());Assert.AreEqual(Vector3.zero,Read(camera,"currentShakeOffset"));
            Call(camera,"RequestShake",shake);yield return null;yield return null;Assert.Greater(((Vector3)Read(camera,"currentShakeOffset")).sqrMagnitude,0);
            Call(game,"TogglePause");yield return null;yield return null;settled=camera.transform.position;
            for(int i=0;i<5;i++){yield return null;Assert.AreEqual(settled,camera.transform.position);}
            Call(game,"TogglePause");yield return null;Assert.AreEqual(0f,Read(camera,"shakeDuration"));
        }
        finally{Object.DestroyImmediate(shake);}
    }
    private static void RefreshAndCheck(MonoBehaviour card,string context)
    {
        var root=(RectTransform)card.transform;
        foreach(var key in new[]{"nameText","descriptionText","levelBadgeText"})
        {
            var text=(TextMeshProUGUI)Read(card,key);Assert.IsNotNull(text,context+" "+key);
            var localized=text.GetComponents<MonoBehaviour>().First(m=>m.GetType().Name=="LocalizedText");Call(localized,"Refresh");text.ForceMeshUpdate();
            Assert.IsFalse(text.isTextOverflowing,context+" "+key+" rect="+text.rectTransform.rect+" parent="+((RectTransform)text.transform.parent).rect+" card="+root.rect+" font="+text.fontSize+" text="+text.text);
            var corners=new Vector3[4];text.rectTransform.GetWorldCorners(corners);
            foreach(var corner in corners){var p=root.InverseTransformPoint(corner);Assert.That(p.x,Is.InRange(root.rect.xMin-0.1f,root.rect.xMax+0.1f),context);Assert.That(p.y,Is.InRange(root.rect.yMin-0.1f,root.rect.yMax+0.1f),context);}
        }
    }
    [UnityTest]public IEnumerator EveryCurrentUpgradeRankFitsCardsInVietnameseAndEnglish()
    {
        var manager=Find("LevelUpManager");Call(manager,"QueueChoice",2);yield return null;
        var cards=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m=>m.GetType().Name=="UpgradeUI").ToArray();Assert.AreEqual(3,cards.Length);
        var upgrades=((IEnumerable)Read(manager,"allUpgrades")).Cast<object>().ToArray();
        foreach(string language in new[]{"en","vi"})
        {
            object[] args={language,null};Assert.IsTrue((bool)Type("PlayerProfile").GetMethod("SaveLanguage").Invoke(null,args));
            foreach(var upgrade in upgrades)for(int rank=1;rank<=(int)Read(upgrade,"maxLevel");rank++)
            {
                foreach(var card in cards)Call(card,"Setup",upgrade,manager,rank);
                Canvas.ForceUpdateCanvases();
                foreach(var card in cards)RefreshAndCheck(card,language+" "+Read(upgrade,"upgradeID")+" rank="+rank);
            }
            var longest=upgrades.OrderByDescending(u=>Enumerable.Range(1,(int)Read(u,"maxLevel")).Max(rank=>((string)Call(u,"GetDescriptionForLevel",rank)).Length)).First();
            foreach(var card in cards)Call(card,"Setup",longest,manager,(int)Read(longest,"maxLevel"));
            yield return null;Canvas.ForceUpdateCanvases();foreach(var card in cards)RefreshAndCheck(card,language+" screenshot");
            SurvivalDemoTests.Capture("upgrade-cards-"+language,1280,720);SurvivalDemoTests.Capture("upgrade-cards-"+language+"-small",960,540);
        }
    }
}
