using System;
using System.Linq;

namespace HamDraft {
    internal static class Offer {
        const string Prefix = "ham.elin.draft.";
        const string Pick = Prefix + "chosen";
        internal const int Size = 3;

        static int Read(string key) => EClass.player.dialogFlags.TryGetValue(key, out int id) ? id : 0;
        internal static int Chosen => Read(Pick);
        internal static int Slot(int index) => Read(Prefix + index);
        internal static bool Pending => Chosen == 0 && Slot(0) > 0;
        internal static SourceElement.Row Find(int id) => EClass.sources.elements.map.TryGetValue(id, out var row) ? row : null;

        static bool Known(int id) {
            return EClass.pc.Evalue(id) != 0 ||
                EClass.pc.elements.dict.Values.Any(e => e.id == id && e.ValueWithoutLink != 0);
        }

        // Offer only named, ranked feats. Skip rows supplied by another mod's sheet.
        static bool Eligible(SourceElement.Row row) {
            if (row == null || row.id <= 0 || row.category != "feat" || row.max < 2 ||
                !ReferenceEquals(row, Find(row.id)) || string.IsNullOrWhiteSpace(row.GetName()) || Known(row.id)) return false;
            var manager = ModManager.Instance;
            if (manager != null)
                foreach (var package in manager.packages)
                    if (package is EMod mod && mod.activated && !mod.builtin && mod.sourceRows.Contains(row)) return false;
            return true;
        }

        internal static bool Deal() {
            if (Chosen != 0 || Pending) return false;
            var pool = EClass.sources.elements.rows.Where(Eligible).Select(row => row.id).Distinct().ToList();
            if (pool.Count < Size) return false;
            var random = new System.Random();
            for (int i = 0; i < Size; i++) {
                int index = random.Next(pool.Count);
                EClass.player.dialogFlags[Prefix + i] = pool[index];
                pool.RemoveAt(index);
            }
            return true;
        }

        internal static bool Claim(int index, SourceElement.Row row) {
            if (index < 0 || index >= Size || !Pending || !Eligible(row) || Slot(index) != row.id) return false;
            // A game callback can fail after the feat has already been applied.
            try { EClass.pc.SetFeat(row.id, 1); }
            finally {
                if (Known(row.id)) EClass.player.dialogFlags[Pick] = row.id;
            }
            return Chosen == row.id;
        }
    }
}
