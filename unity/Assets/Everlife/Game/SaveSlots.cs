using System;
using System.Collections.Generic;
using Everlife.Core;

namespace Everlife.Game
{
    /// <summary>Where saved games are kept: one text per slot name. Unity writes files, for example.</summary>
    public interface ISaveStore { IEnumerable<string> Slots(); /// <summary>Null when there is no such slot.</summary>
        string Read(string slot); void Write(string slot, string json); void Delete(string slot); }

    /// <summary>Keeps saves only while the program runs (tests).</summary>
    public sealed class MemoryStore : ISaveStore
    {
        readonly Map<string> m = new Map<string>(); public IEnumerable<string> Slots() => m.Keys; public string Read(string slot) => m[slot]; public void Write(string slot, string json) => m[slot] = json; public void Delete(string slot) => m.Remove(slot);
    }

    /// <summary>The list of saved games (src/core/save.ts): at most five, newest first; a damaged one is left out instead of stopping the game.</summary>
    public sealed class SaveSlots
    {
        readonly ISaveStore store; public SaveSlots(ISaveStore store) { this.store = store; }
        /// <summary>False after a save that did not work (full or forbidden storage).</summary>
        public bool StorageOk { get; private set; } = true;
        public bool Save(string slot, GameState st) { try { store.Write(slot, Json.Write(Saves.Pack(slot, st))); StorageOk = true; } catch (Exception) { StorageOk = false; } return StorageOk; }
        public List<SaveSlot> List()
        {
            var r = new List<SaveSlot>(); try { foreach (var k in store.Slots()) { SaveSlot s; try { s = Json.Read<SaveSlot>(store.Read(k)); } catch (Exception) { continue; } if (s?.slot != null) r.Add(s); } } catch (Exception) { /* no access */ }
            return Js.Sort(r, (a, b) => b.time - a.time);
        }
        public void Remove(string slot) { try { store.Delete(slot); } catch (Exception) { /* not there */ } }
    }
}
