using Assets.Scripts.UI;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace StationpediaFix;


[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static new ManualLogSource Logger;
        
    private void Awake()
    {
        // Plugin startup logic
        Logger = base.Logger;
        Logger.LogInfo($"Plugin {PluginInfo.PLUGIN_GUID} is loaded!");

        Harmony harmony = new Harmony(PluginInfo.PLUGIN_GUID);
        harmony.PatchAll();
    }
}

[HarmonyPatch(typeof(Stationpedia), nameof(Stationpedia.Awake), MethodType.Normal)]
public static class Stationpedia_fix
{
    // 目标触发值与修改后的值
    private static readonly float triggerCellY = 33f;
    private static readonly float targetCellY = 50f;

    private const float Tolerance = 0.01f;

    [HarmonyPostfix]
    public static void Postfix()
    {
        Debug.Log("[Stationpedia Fix] Stationpedia Awake() postfix");

        //1.
        //搜索Stationpedia组件实例, 会有2个
        //只有挂在了组件的游戏对象名为Stationpedia的那个才是正确的
        Stationpedia[] components = Object.FindObjectsByType<Stationpedia>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        GameObject stationpedia = null;

        foreach (Stationpedia component in components)
        {
            if (component?.gameObject.name == "Stationpedia")
            {
                stationpedia = component.gameObject;
                break;
            }
        }

        if (stationpedia == null)
        {
            Debug.LogError("[Stationpedia Fix] Unable to find Stationpedia gameobject");
            return;
        }

        // 2. 定位到 LayoutGroup 节点
        // 注意：Transform.Find 相对路径不需要包含根节点 "Stationpedia" 本身
        string relativePath = "HelpWindow/UniversalPage/Content/LayoutGroup";
        Transform layoutGroupTransform = stationpedia.transform.Find(relativePath);

        // 如果找不到指定路径， fallback 为使用 stationpedia 根节点遍历，防止路径稍有变动就失效
        Transform searchRoot = layoutGroupTransform != null ? layoutGroupTransform : stationpedia.transform;

        if (layoutGroupTransform == null)
        {
            Debug.LogError($"[Stationpedia Fix] 路径 {relativePath} 未找到");
            return;
        }

        // 3. 一键获取 searchRoot 下所有（包含深层子节点、隐藏节点）的 GridLayoutGroup 组件
        GridLayoutGroup[] childGrids = searchRoot.GetComponentsInChildren<GridLayoutGroup>(true);

        int modifiedCount = 0;
        foreach (GridLayoutGroup grid in childGrids)
        {
            if (Mathf.Abs(grid.cellSize.y - triggerCellY) < Tolerance)
            {
                grid.cellSize = new Vector2(grid.cellSize.x, targetCellY);

                // 标记修改并立即刷新布局
                modifiedCount++;
                //LayoutRebuilder.ForceRebuildLayoutImmediate(grid.GetComponent<RectTransform>());

                Plugin.Logger.LogInfo($"[Stationpedia Fix] 成功修改 UI 节点: {grid.gameObject.name} 的 cellSize 为 {grid.cellSize}");
            }
        }

        Plugin.Logger.LogInfo($"[Stationpedia Fix] 处理完成，共修改了 {modifiedCount} 个 GridLayoutGroup 组件。");
    }
}
