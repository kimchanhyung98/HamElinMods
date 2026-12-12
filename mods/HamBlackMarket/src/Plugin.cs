using System;
using BepInEx;
using HamShared;
using HarmonyLib;
using static HamShared.HamText;

namespace HamBlackMarket {
    [BepInPlugin(Id, "Ham Black Market", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.blackmarket";

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static bool Ready => EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
            && EClass.pc != null && EClass.player != null && EClass.player.dialogFlags != null;

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result || !Ready) return;
            HamLog.Guard("system menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton("Ham Black Market", () => {
                    HamMenu.CloseAll(ham);
                    Later(Show)();
                });
            });
        }

        static Action Later(Action action, Dialog previous = null) {
            var player = EClass.player;
            return () => EClass.core.actionsNextFrame.Add(() => HamLog.Guard("dialog", () => {
                if (!Ready || !ReferenceEquals(player, EClass.player)) return;
                if (previous) previous.Close();
                action();
            }));
        }

        const string Sold = Id + ".sold";
        static readonly string[] Goods = { "plat", "casino_coin", "medal" };
        static bool Calendar => EClass.world != null && EClass.world.date != null;
        static int Day {
            get {
                var date = EClass.world.date;
                return (date.year * 12 + date.month) * 32 + date.day;
            }
        }
        static bool Bought(int day) => EClass.player.dialogFlags.TryGetValue(Sold, out int last) && last >= day;

        sealed class Offer {
            internal readonly int Date, Cost, Count;
            internal readonly string Payment, Product;

            internal Offer(int day, int slot) {
                Date = day;
                Product = Goods[(day + slot) % Goods.Length];
                Payment = slot == 0 ? "money" : Product == "plat" ? "casino_coin" : "plat";
                int rate = (day / 3 + slot) % 4;
                Count = Product == "plat" ? 3 : Product == "medal" ? 1 : 30;
                Cost = Payment == "money" ? 900 + 150 * rate : Payment == "plat" ? 2 + rate : 20 + 5 * rate;
            }

            internal string Label => EClass.sources.things.map[Payment].GetName() + " ×" + Cost
                + " → " + EClass.sources.things.map[Product].GetName() + " ×" + Count;
        }

        static void Show() {
            if (!Calendar) return;
            int today = Day;
            if (Bought(today)) {
                Dialog.Ok(T("오늘의 거래를 마쳤다. 내일 다시 오자."));
                return;
            }
            Dialog.Choice(T("하루에 한 번만 거래할 수 있다. 왼쪽을 내고 오른쪽을 받는다."), d => {
                for (int i = 0; i < 2; i++) {
                    var lot = new Offer(today, i);
                    d.AddButton(lot.Label, Later(() => {
                        Dialog.YesNo(T("이 조건으로 거래할까?") + "\n" + lot.Label, Later(() => Buy(lot)));
                    }, d), false);
                }
                d.AddButton(Lang.Get("cancel"));
            });
        }

        static void Buy(Offer lot) {
            if (!Calendar) return;
            if (lot.Date != Day || Bought(lot.Date)) {
                Show();
                return;
            }
            var pc = EClass.pc;
            int before = pc.GetCurrency(lot.Product);
            if (before > int.MaxValue - lot.Count || pc.GetCurrency(lot.Payment) < lot.Cost) {
                Dialog.Ok(T("소지금을 확인하자."));
                return;
            }
            if (!pc.TryPay(lot.Cost, lot.Payment)) {
                Dialog.Ok(T("소지금을 확인하자."));
                return;
            }
            EClass.player.dialogFlags[Sold] = lot.Date;
            try {
                pc.ModCurrency(lot.Count, lot.Product);
            } catch {
                // A failed delivery may have credited the wallet before throwing.
                if (pc.GetCurrency(lot.Product) == before) {
                    pc.ModCurrency(lot.Cost, lot.Payment);
                    EClass.player.dialogFlags.Remove(Sold);
                }
                throw;
            }
            Msg.SayRaw(lot.Label);
        }
    }
}
