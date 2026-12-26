using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Comfort.Common;
using DoorRandomizer.Sync.Models;
using DoorRandomizer.Sync.Patches;
using EFT;
using EFT.Interactive;
using Fika.Core.Modding;
using Fika.Core.Modding.Events;
using Fika.Core.Networking;

namespace DoorRandomizer.Sync;

[BepInPlugin("com.ozen.doorrandomizer.sync", "DoorRandomizer.Sync", "1.2.0")]
[BepInDependency("com.fika.core", "3.0.0")]
[BepInDependency("xyz.drakia.doorrandomizer", "1.9.0")]
public class DoorRandomizerSync : BasePlugin
{
    internal static ManualLogSource _logSource;

    public override void Load()
    {
        _logSource = Log;

        FikaEventDispatcher.SubscribeEvent<FikaNetworkManagerCreatedEvent>(OnFikaNetworkManagerCreatedEvent);

        new AwakePatch().Enable();
    }

    private static void OnFikaNetworkManagerCreatedEvent(FikaNetworkManagerCreatedEvent createNetworkManager)
    {
        switch (createNetworkManager.Manager)
        {
            case FikaClient client:
                client.RegisterPacket<DoorsSyncPacket>(HandleDoorsSyncPacket);
                return;
        }
    }

    private static void HandleDoorsSyncPacket(DoorsSyncPacket packet)
    {
        _logSource.LogInfo($"Received packet to sync {packet.NetIds.Length} doors");

        var changedDoorIds = new HashSet<int>(packet.NetIds);
        foreach (var interactiveObject in Singleton<GameWorld>.Instance.WorldInteractiveObjects())
        {
            if (!changedDoorIds.Contains(interactiveObject.NetId)) continue;

            // Simple door state switch so no need to receive the new door state via packet
            interactiveObject.DoorState =
                interactiveObject.InitialDoorState == EDoorState.Open
                    ? EDoorState.Shut
                    : EDoorState.Open;

            // Trigger "OnEnable" to make sure the properties are set correctly for interaction
            interactiveObject.OnEnable();
        }
    }
}
