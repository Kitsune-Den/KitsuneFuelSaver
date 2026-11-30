using HarmonyLib;
using System.Reflection;
using System.Runtime.CompilerServices;

public class KitsuneFuelSaver : IModApi
{
    public void InitMod(Mod mod)
    {
        Log.Out("[KitsuneFuelSaver] Loading Harmony patches");
        Harmony harmony = new Harmony(GetType().ToString());
        harmony.PatchAll(Assembly.GetExecutingAssembly());
    }

    // Workstation module indices from TileEntityWorkstation.Module enum:
    //   0 = Tools, 1 = Input, 2 = Output, 3 = Fuel, 4 = Material_Input (forge-style smelting)
    // Only fueled workstations (module 3) actually burn resources when idle,
    // so the patches short-circuit for anything else.
    private const int ModuleFuel = 3;

    // input[0..2] are the user-facing input slots (campfire cooking slots /
    // forge smelt input). Material stockpile slots come after at
    // [3..3+materialNames.Length-1]. Anything staged in the raw slots means
    // there's still work for the fire, campfire and forge alike.
    private static bool HasRawInput(TileEntityWorkstation te)
    {
        if (te.input == null) return false;
        int materialCount = te.materialNames != null ? te.materialNames.Length : 0;
        int rawSlotEnd = te.input.Length - materialCount;
        for (int i = 0; i < rawSlotEnd; i++)
        {
            if (!te.input[i].IsEmpty()) return true;
        }
        return false;
    }

    // Window closed: the tile entity runs itself, on the host (single-player,
    // listen host, or dedicated server).
    [HarmonyPatch(typeof(TileEntityWorkstation), nameof(TileEntityWorkstation.UpdateTick))]
    private static class Patch_TileEntityWorkstation_UpdateTick
    {
        private static void Postfix(TileEntityWorkstation __instance)
        {
            if (!__instance.isBurning) return;
            if (__instance.isModuleUsed == null) return;
            if (!__instance.isModuleUsed[ModuleFuel]) return;

            // Don't touch state while the player has the UI open. When a recipe is
            // queued, fuelWindow.TurnOn() flips IsBurning BEFORE syncTEfromUI() copies
            // the UI queue into TE.queue, so there's a window where isBurning=true
            // and hasRecipeInQueue()=false. syncTEfromUI doesn't re-sync isBurning,
            // so a false-flip here sticks past the UI close and stalls the recipe.
            // The open window is handled by Patch_WorkstationWindowGroup_Update below.
            if (__instance.IsUserAccessing()) return;

            if (__instance.hasRecipeInQueue()) return;
            if (HasRawInput(__instance)) return;

            __instance.IsBurning = false;
        }
    }

    // Window open: the UI owns the fire (the crafting queue lives in the window
    // and only copies back to the tile entity on close), so the tile entity patch
    // above stands back. Without this, a campfire or forge you're watching keeps
    // burning after the last item finishes, until you close the window.
    //
    // Only acts on the transition from "had work" to "no work" while lit, so a
    // player who lights the fire before loading it isn't fought by the mod.
    // Runs wherever the window runs: the host in single-player and listen games,
    // the player's own game on a dedicated server (only if they have the mod).
    [HarmonyPatch(typeof(XUiC_WorkstationWindowGroup), nameof(XUiC_WorkstationWindowGroup.Update))]
    private static class Patch_WorkstationWindowGroup_Update
    {
        private static void Postfix(XUiC_WorkstationWindowGroup __instance)
        {
            if (__instance.windowGroup == null || !__instance.windowGroup.isShowing) return;

            XUiC_WorkstationFuelGrid fuelWindow = __instance.fuelWindow;
            XUiC_CraftingQueue craftingQueue = __instance.craftingQueue;
            if (fuelWindow == null || craftingQueue == null) return;

            TileEntityWorkstation te = __instance.WorkstationData?.TileEntity;
            if (te == null || te.isModuleUsed == null || !te.isModuleUsed[ModuleFuel]) return;

            WindowState state = WindowState.For(__instance);
            if (!fuelWindow.isOn)
            {
                state.HadWork = false;
                return;
            }

            if (QueueHasRecipe(craftingQueue) || HasRawInput(te))
            {
                state.HadWork = true;
                return;
            }

            if (!state.HadWork) return;

            state.HadWork = false;
            fuelWindow.TurnOff();
        }

        private static bool QueueHasRecipe(XUiC_CraftingQueue queue)
        {
            // XUiC_RecipeStack clears its recipe when the last item comes out.
            // A recipe stuck on a full output grid still counts as work, same as vanilla.
            XUiC_RecipeStack[] stacks = queue.GetRecipesToCraft();
            for (int i = 0; i < stacks.Length; i++)
            {
                if (stacks[i] != null && stacks[i].HasRecipe()) return true;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(XUiC_WorkstationWindowGroup), nameof(XUiC_WorkstationWindowGroup.OnOpen))]
    private static class Patch_WorkstationWindowGroup_OnOpen
    {
        // Each window group instance is reused for every station of its kind, so
        // forget what the previous station was doing.
        private static void Postfix(XUiC_WorkstationWindowGroup __instance)
        {
            WindowState.For(__instance).HadWork = false;
        }
    }

    private class WindowState
    {
        private static readonly ConditionalWeakTable<XUiC_WorkstationWindowGroup, WindowState> states =
            new ConditionalWeakTable<XUiC_WorkstationWindowGroup, WindowState>();

        public bool HadWork;

        public static WindowState For(XUiC_WorkstationWindowGroup group)
        {
            return states.GetOrCreateValue(group);
        }
    }
}
