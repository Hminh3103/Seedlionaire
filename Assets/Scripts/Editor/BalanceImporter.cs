using System;
using System.IO;
using Seedlionaire.Upgrades;
using UnityEditor;
using UnityEngine;

namespace Seedlionaire.EditorTools
{
    /// <summary>
    /// Ghi số liệu từ Tools/balance.json vào Assets/ScriptableObjects/ProductionConfig.asset.
    /// Quy trình cân bằng: sửa balance.json → chạy "python Tools/balance_sim.py" → bấm menu này.
    /// </summary>
    public static class BalanceImporter
    {
        public const string ConfigPath = "Assets/ScriptableObjects/ProductionConfig.asset";
        const string JsonPath = "Tools/balance.json";

        [Serializable] class JLevel { public double cost; public float manualMult; public double autoGramsPerSec; }
        [Serializable] class JStage { public string id; public float expansionCostFactor; public float expansionGrowth; public JLevel[] levels; }
        [Serializable] class JBrand { public double cost; public float mult; }
        [Serializable] class JRoot { public double goalPackages; public double autoPackPrice; public JStage[] stages; public JBrand[] brand; }

        [MenuItem("Seedlionaire/Apply Balance JSON")]
        public static ProductionConfig Apply()
        {
            var cfg = BuildKit.LoadOrCreateAsset<ProductionConfig>(ConfigPath);
            if (!File.Exists(JsonPath)) { Debug.LogError("Không thấy " + JsonPath); return cfg; }
            var root = JsonUtility.FromJson<JRoot>(File.ReadAllText(JsonPath));

            cfg.stages = new ProductionConfig.StageDef[5];
            for (int i = 0; i < 5; i++)
            {
                var js = root.stages[i];
                var id = (StageId)i;
                string key = id.ToString().ToLowerInvariant();
                var st = new ProductionConfig.StageDef
                {
                    id = id,
                    nameKey = "stage_" + key,
                    expansionCostFactor = js.expansionCostFactor,
                    expansionGrowth = js.expansionGrowth,
                    levels = new ProductionConfig.LevelDef[ProductionConfig.LevelCount],
                };
                for (int l = 0; l < ProductionConfig.LevelCount; l++)
                {
                    var jl = js.levels[l];
                    st.levels[l] = new ProductionConfig.LevelDef
                    {
                        nameKey = $"lv_{key}_{l + 1}",
                        descKey = $"desc_{key}_{l + 1}",
                        cost = jl.cost,
                        manualMult = jl.manualMult,
                        autoGramsPerSec = jl.autoGramsPerSec,
                    };
                }
                cfg.stages[i] = st;
            }

            cfg.brand = new ProductionConfig.BrandDef[root.brand.Length];
            for (int b = 0; b < root.brand.Length; b++)
                cfg.brand[b] = new ProductionConfig.BrandDef { nameKey = $"brand_{b + 1}", cost = root.brand[b].cost, mult = root.brand[b].mult };

            EditorUtility.SetDirty(cfg);

            var eco = BuildKit.LoadOrCreateAsset<Seedlionaire.Economy.EconomyConfig>(CommonBuilder.EconomyConfigPath);
            eco.goalPackages = root.goalPackages;
            eco.basePackPrice = root.autoPackPrice;
            EditorUtility.SetDirty(eco);
            AssetDatabase.SaveAssets();
            Debug.Log("[Seedlionaire] Đã ghi số liệu cân bằng vào " + ConfigPath);
            return cfg;
        }
    }
}
