$ErrorActionPreference = 'Stop'
$rules = Get-Content -Raw -LiteralPath "$PSScriptRoot/../src/Survey.cs"
$rules += Get-Content -Raw -LiteralPath "$PSScriptRoot/../src/Challenge.cs"
$rules += Get-Content -Raw -LiteralPath "$PSScriptRoot/SurveyFixtures.cs"
Add-Type -TypeDefinition ($rules + @'
namespace HamOneChest {
    public static class Tests {
        static void Check(bool ok, string name) {
            if (!ok) throw new System.Exception(name);
        }

        static Challenge Start() => new Challenge { Home = 1, Chest = 42, Name = "Chest", Started = 20, LastDay = 20, Used = 7, Capacity = 10 };

        static void CheckShortcuts() {
            var scan = new Survey();
            var run = Start();
            var pack = EClass.pc.things;
            pack.Add(new Thing { uid = 1, invY = 1, trait = new TraitAbility() });
            pack.Add(new Thing { uid = 2, invY = 0, trait = new TraitAbility() });
            pack.Add(new Thing { uid = 3, isEquipped = true });
            run.Check(21, false, scan.Scan(run));
            Check(run.State == Result.Active && run.Days == 1, "ability shortcuts do not fail midnight");

            pack.Add(new Thing { uid = 4, invY = 1 });
            var items = scan.Scan(run);
            Check(items.Carried == 1, "a physical hotbar item still uses a slot");
            run.Used = run.Capacity - 1;
            run.Check(21, false, items);
            Check(run.State == Result.Active, "shortcuts do not overflow an exact fit");
            run.Check(22, false, items);
            Check(run.State == Result.Midnight, "a physical hotbar item fails midnight");
            pack.Clear();
        }

        public static void Run() {
            CheckShortcuts();
            var run = Start();
            var home = new Inventory { AtHome = true, Found = true, Used = 7, Capacity = 10, Carried = 3 };
            Check(!run.Check(20, false, home) && run.State == Result.Active, "exactly enough slots");
            home.Used = 10;
            home.Carried = 0;
            Check(run.Check(20, false, home) && run.Used == 10, "deposit changes the stored count");
            Check(run.Check(21, false, home) && run.Days == 1, "survive midnight");
            Check(!run.Check(21, false, home), "no repeated day credit");
            Check(run.Check(24, false, new Inventory()) && run.Days == 4 && run.Used == 10, "away with empty packs");
            run.Check(24, false, new Inventory { Carried = 1 });
            Check(run.State == Result.Full && !run.Check(25, false, home), "away over capacity ends run");
            run = Start();
            run.Check(21, false, new Inventory { Carried = 1 });
            Check(run.State == Result.Midnight && run.Days == 0, "midnight inspection");
            run = Start();
            run.Check(20, false, new Inventory { AtHome = true });
            Check(run.State == Result.ChestLost, "bound chest missing");
            run = Start();
            run.Check(20, false, new Inventory { Other = "bag" });
            Check(run.State == Result.OtherStorage && run.Problem == "bag", "second container");
            run = Start();
            run.Check(20, false, new Inventory { Dropped = "log" });
            Check(run.State == Result.OnFloor && run.Problem == "log", "ground stash");
            run = Start();
            run.Check(20, true, new Inventory());
            Check(run.State == Result.Died, "death");
            run = Start();
            run.State = Result.Abandoned;
            Check(!run.Check(25, false, home) && run.Days == 0, "abandoned");
        }
    }
}
'@)
[HamOneChest.Tests]::Run()
'PASS Ham One Chest rules'
