using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Ipc.Exceptions;
using EmoteCounterHonorific.Configs;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;

namespace EmoteCounterHonorific.Interop;

public class EmoteCounterIpc(IDalamudPluginInterface pluginInterface)
{
    private ICallGateSubscriber<string> GetGroups { get; } = pluginInterface.GetIpcSubscriber<string>("EmoteCounter.GetGroups");
    private ICallGateSubscriber<string, long> GetGlobalTotal { get; } = pluginInterface.GetIpcSubscriber<string, long>("EmoteCounter.GetGlobalTotal");
    private ICallGateSubscriber<string, string, long> GetGroupTotal { get; } = pluginInterface.GetIpcSubscriber<string, string, long>("EmoteCounter.GetGroupTotal");

    public List<CharacterGroup>? TryGetGroups() {
        try {
            return JsonConvert.DeserializeObject<List<CharacterGroup>>(GetGroups.InvokeFunc());
        } catch (IpcError) {
            return null;
        }
    }

    public bool TryGetTotal(EmoteConfig emoteConfig, out uint total) {
        total = 0;

        var counterNames = EmoteCounterSynchronizer.EMOTE_NAME_TO_IDS
            .Where(p => p.Value.Overlaps(emoteConfig.EmoteIds))
            .Select(p => p.Key)
            .ToList();

        if (counterNames.Count == 0) {
            return false;
        }

        try {
            var sum = 0L;
            foreach (var counterName in counterNames) {
                var value = emoteConfig.CounterSource == CounterSource.Global ? GetGlobalTotal.InvokeFunc(counterName) : GetGroupTotal.InvokeFunc(emoteConfig.CounterGroupId, counterName);
                
                if (value < 0) {
                    return false;
                }
                
                sum += value;
            }

            total = (uint) sum;
            return true;
        } catch (IpcError) {
            return false;
        }
    }
}
