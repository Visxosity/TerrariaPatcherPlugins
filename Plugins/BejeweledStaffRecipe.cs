using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using Terraria.GameContent.Creative;
using Terraria.ID;

namespace VisxositysPluginSuite
{
    [PluginDescription("Makes the Bejeweled Staff craftable at a Mythril/Orichalcum Anvil using all 7 gem staves,\n" +
                       "and clears its Deprecated flag so saves keep it.")]
    public class BejeweledStaffRecipe : PluginBase, IPluginInitialize, IPluginUpdate
    {
        /// <inheritdoc />
        public override bool RequiresRestart
        {
            get { return true; }
        }

        private static readonly Color BabyBlue = new Color(137, 207, 240);
        private static readonly Color DeepRed = new Color(220, 35, 45);

        private bool recipeAdded;

        public void OnInitialize()
        {
            TryEnsureSetup();
        }

        public void OnUpdate()
        {
            if (!recipeAdded)
                TryEnsureSetup();
        }

        private void TryEnsureSetup()
        {
            if (ItemID.Sets.Deprecated != null && ItemID.BejeweledStaff < ItemID.Sets.Deprecated.Length)
                ItemID.Sets.Deprecated[ItemID.BejeweledStaff] = false;

            if (recipeAdded || Main.recipe == null || Recipe.numRecipes <= 0)
                return;

            if (HasBejeweledStaffRecipe())
            {
                recipeAdded = true;
                return;
            }

            try
            {
                EnsureRecipeCapacity();

                Recipe newRecipe = new Recipe();
                newRecipe.createItem.SetDefaults(ItemID.BejeweledStaff);
                newRecipe.createItem.stack = 1;
                newRecipe.SetIngredients(
                    ItemID.AmethystStaff, 1,
                    ItemID.TopazStaff, 1,
                    ItemID.SapphireStaff, 1,
                    ItemID.EmeraldStaff, 1,
                    ItemID.RubyStaff, 1,
                    ItemID.DiamondStaff, 1,
                    ItemID.AmberStaff, 1);
                newRecipe.SetCraftingStation(TileID.MythrilAnvil);

                FieldInfo currentRecipeField = typeof(Recipe).GetField("currentRecipe", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (currentRecipeField == null)
                    throw new MissingFieldException("Terraria.Recipe", "currentRecipe");
                currentRecipeField.SetValue(null, newRecipe);

                InvokeRecipeStatic("AddRecipe");
                InvokeRecipeStatic("CreateRequiredItemQuickLookups");
                Recipe.UpdateWhichItemsAreMaterials();
                InvokeRecipeStatic("UpdateMaterialFieldForAllRecipes");
                Recipe.UpdateWhichItemsAreCrafted();
                InvokeRecipeStatic("UpdateInheritedTilesUsedInRecipes");

                RefreshExistingPlayerStaves();

                if (ContentSamples.ItemsByType != null && ContentSamples.ItemsByType.Count > 0)
                {
                    Item sample;
                    if (!ContentSamples.ItemsByType.TryGetValue(ItemID.BejeweledStaff, out sample) || sample == null || sample.type <= 0)
                    {
                        sample = new Item();
                        sample.SetDefaults(ItemID.BejeweledStaff);
                        if (sample.type > 0)
                            ContentSamples.ItemsByType[ItemID.BejeweledStaff] = sample;
                    }

                    if (sample != null && sample.type > 0)
                    {
                        if (ContentSamples.ItemCreativeSortingId != null &&
                            !ContentSamples.CreativeHelper.ShouldRemoveFromList(sample))
                        {
                            ContentSamples.ItemCreativeSortingId[ItemID.BejeweledStaff] =
                                new ContentSamples.CreativeHelper.ItemGroupAndOrderInGroup(sample);
                        }

                        if (CreativeItemSacrificesCatalog.Instance != null &&
                            CreativeItemSacrificesCatalog.Instance.SacrificeCountNeededByItemId != null)
                        {
                            Dictionary<int, int> sacrificeMap = CreativeItemSacrificesCatalog.Instance.SacrificeCountNeededByItemId;
                            if (!sacrificeMap.ContainsKey(ItemID.BejeweledStaff))
                                sacrificeMap[ItemID.BejeweledStaff] = 1;
                        }
                    }
                }

                recipeAdded = true;
                if (!Main.gameMenu && Main.netMode != 2)
                    Main.NewText("[BejeweledStaffRecipe] Added Bejeweled Staff recipe (all 7 gem staves @ Mythril/Orichalcum Anvil).", BabyBlue.R, BabyBlue.G, BabyBlue.B);
            }
            catch (Exception ex)
            {
                recipeAdded = true;
                if (!Main.gameMenu && Main.netMode != 2)
                    Main.NewText("[BejeweledStaffRecipe] Failed to add recipe: " + ex.Message, DeepRed.R, DeepRed.G, DeepRed.B);
            }
        }

        private static bool HasBejeweledStaffRecipe()
        {
            int count = Math.Min(Recipe.numRecipes, Main.recipe.Length);
            for (int i = 0; i < count; i++)
            {
                Recipe r = Main.recipe[i];
                if (r != null && r.createItem != null && r.createItem.type == ItemID.BejeweledStaff)
                    return true;
            }
            return false;
        }

        private static void EnsureRecipeCapacity()
        {
            if (Recipe.numRecipes < Main.recipe.Length)
                return;

            int newSize = Main.recipe.Length + 64;
            Array.Resize(ref Main.recipe, newSize);
            for (int i = Recipe.numRecipes; i < newSize; i++)
                Main.recipe[i] = new Recipe();

            if (Main.availableRecipe != null && Main.availableRecipe.Length < newSize)
                Array.Resize(ref Main.availableRecipe, newSize);

            if (Recipe.maxRecipes < newSize)
                Recipe.maxRecipes = newSize;
        }

        private static void RefreshExistingPlayerStaves()
        {
            if (Main.gameMenu || Main.LocalPlayer == null || !Main.LocalPlayer.active)
                return;

            Player player = Main.LocalPlayer;
            RefreshMaterialFlags(player.inventory);
            if (player.bank != null) RefreshMaterialFlags(player.bank.item);
            if (player.bank2 != null) RefreshMaterialFlags(player.bank2.item);
            if (player.bank3 != null) RefreshMaterialFlags(player.bank3.item);
            if (player.bank4 != null) RefreshMaterialFlags(player.bank4.item);
        }

        private static void RefreshMaterialFlags(Item[] items)
        {
            if (items == null)
                return;

            for (int i = 0; i < items.Length; i++)
            {
                Item item = items[i];
                if (item != null && item.type > 0 && item.stack > 0 &&
                    item.type < ItemID.Sets.IsAMaterial.Length &&
                    ItemID.Sets.IsAMaterial[item.type])
                {
                    item.material = true;
                }
            }
        }

        private static void InvokeRecipeStatic(string methodName)
        {
            MethodInfo method = typeof(Recipe).GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (method == null)
                throw new MissingMethodException("Terraria.Recipe", methodName);
            method.Invoke(null, null);
        }
    }
}
