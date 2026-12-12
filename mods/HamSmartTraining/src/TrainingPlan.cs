using System;
using System.Collections.Generic;
using System.Linq;

namespace HamSmartTraining {
    // One upcoming lesson per marked skill. Only the marks survive a save, never prices or eligibility.
    internal sealed class TrainingPlan {
        internal sealed class Lesson {
            internal TrainerKind Kind;
            internal TrainState State;
            internal Element Skill;
            internal int Price;
            internal bool Known;
        }

        internal readonly List<Lesson> Lessons = new List<Lesson>();
        internal int Contracts, ContractOrens;
        internal long Tuition, PlatinumLeft, OrensLeft;

        static string Prefix(TrainerKind kind) => "ham_lesson_" + kind.Id + "_";

        internal static bool Marked(TrainerKind kind, int id) {
            return EClass.player.dialogFlags.ContainsKey(Prefix(kind) + id);
        }

        internal static void Toggle(TrainerKind kind, int id) {
            var flags = EClass.player.dialogFlags;
            string key = Prefix(kind) + id;
            if (!flags.Remove(key)) flags[key] = 1;
        }

        internal static TrainingPlan Read() {
            var plan = new TrainingPlan();
            var pc = EClass.pc;
            foreach (var kind in Trainers.All) {
                string prefix = Prefix(kind);
                if (!EClass.player.dialogFlags.Keys.Any(key => key.StartsWith(prefix, StringComparison.Ordinal))) continue;
                var state = SmartTrain.StateOf(kind);
                bool needsContract = false;
                foreach (var row in Trainers.Skills(kind)) {
                    if (!Marked(kind, row.id)) continue;
                    var skill = Element.Create(row.id);
                    int cost = state == TrainState.GuildOnly ? 0 : Trainers.Cost(skill, kind);
                    plan.Lessons.Add(new Lesson {
                        Kind = kind, State = state, Skill = skill, Price = cost, Known = pc.elements.HasBase(row.id)
                    });
                    plan.Tuition += cost;
                    if (cost > 0 && (state == TrainState.Here || state == TrainState.Far)) needsContract = true;
                }
                if (needsContract) plan.Contracts++;
            }
            // Spend whole contract fees in orens first, leaving as much platinum as possible for lessons.
            int orens = pc.GetCurrency("money");
            int inOrens = Math.Min(plan.Contracts, Math.Max(0, orens) / Trainers.ContractMoney);
            plan.ContractOrens = inOrens * Trainers.ContractMoney;
            plan.OrensLeft = (long)orens - plan.ContractOrens;
            plan.PlatinumLeft = pc.GetCurrency("plat") - plan.Tuition - (plan.Contracts - inOrens) * Trainers.ContractPlat;
            return plan;
        }
    }
}
