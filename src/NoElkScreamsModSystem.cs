using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace NoElkScreamsClient
{
    public sealed class NoElkScreamsModSystem : ModSystem
    {
        private Harmony harmony;

        public override void StartClientSide(ICoreClientAPI api)
        {
            // Patch the concrete client world accessor only. No server-side code or
            // server asset patches are loaded by this mod.
            SoundPlaybackPatch.WorldAccessorType = api.World.GetType();

            harmony = new Harmony("allani.noelkscreamsclient");
            harmony.PatchAll(typeof(NoElkScreamsModSystem).Assembly);

            api.Logger.Notification("[No Elk Screams (Client)] Loaded. Suppressing sound assets whose path contains 'elk'.");
        }

        public override void Dispose()
        {
            if (harmony != null)
            {
                harmony.UnpatchAll("allani.noelkscreamsclient");
                harmony = null;
            }

            base.Dispose();
        }
    }

    [HarmonyPatch]
    internal static class SoundPlaybackPatch
    {
        internal static Type WorldAccessorType;

        private static readonly HashSet<string> PatchedMethods = new HashSet<string>(StringComparer.Ordinal);

        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> TargetMethods()
        {
            if (WorldAccessorType == null) yield break;

            // Include methods declared on the concrete accessor and its base classes.
            for (Type type = WorldAccessorType; type != null; type = type.BaseType)
            {
                MethodInfo[] methods;
                try
                {
                    methods = type.GetMethods(
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic |
                        BindingFlags.DeclaredOnly
                    );
                }
                catch
                {
                    continue;
                }

                foreach (MethodInfo method in methods)
                {
                    if (method.IsAbstract || method.IsGenericMethodDefinition) continue;

                    string name = method.Name;
                    if (name != "PlaySoundAt" &&
                        name != "PlaySoundFor" &&
                        name != "PlaySound" &&
                        name != "PlaySoundAtAndGetDuration")
                    {
                        continue;
                    }

                    ParameterInfo[] parameters = method.GetParameters();
                    if (parameters.Length == 0) continue;

                    Type first = parameters[0].ParameterType;
                    if (first != typeof(SoundAttributes) && first != typeof(AssetLocation))
                    {
                        continue;
                    }

                    string key = method.DeclaringType.FullName + "." + method;
                    if (PatchedMethods.Add(key)) yield return method;
                }
            }
        }

        [HarmonyPrefix]
        private static bool Prefix(object[] __args)
        {
            if (__args == null || __args.Length == 0 || __args[0] == null)
            {
                return true;
            }

            string assetPath = GetAssetPath(__args[0]);
            if (string.IsNullOrEmpty(assetPath))
            {
                return true;
            }

            // The original content mod changes the sound assigned to an elk AI task.
            // The client receives spatial sound playback, so the most portable client
            // interception point is the sound asset itself. Vanilla elk sound assets
            // are expected to use an asset path containing "elk".
            if (assetPath.IndexOf("elk", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return false; // Skip this playback on this client only.
            }

            return true;
        }

        private static string GetAssetPath(object soundArgument)
        {
            if (soundArgument is AssetLocation location)
            {
                return location.ToString();
            }

            if (soundArgument is SoundAttributes attributes)
            {
                return attributes.Location == null ? null : attributes.Location.ToString();
            }

            return null;
        }
    }
}
