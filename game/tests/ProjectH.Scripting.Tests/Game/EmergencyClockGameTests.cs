using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 042 - Emergency on the clock. The criteria about the game; the Scripting criteria are in
// Emergency/EmergencyClockTests.cs.
//
// Where each criterion is checked:
// - AC-19 (on the City stage with the starting city and no fire station, StartFire on (0, 0) right after a month begins:
//   the marker at scale 1 until 4 s, 1.5 after 4 s, 2 after 8 s, and after 12 s the house gone from %Buildings with its
//   marker, the other 19 houses untouched; at 4x the house gone 3 real seconds after the fire starts; paused for 5 real
//   seconds, the marker at scale 1 and the house there) and AC-20 (after a Run that builds a fire station and hires six
//   firefighters, and the next month step, a fire on (1, 0) is put out within 3.5 clock seconds and its house stays):
//   EmergencyClockGameTests below (game/tests/godot/spec042_emergency_clock.gd).
// - Spec 041's AC-24 Godot checks restated by this spec: Game/EmergencyGameTests.cs.
//
// What no test here judges (a person's check): that the flames visibly grow at 1.5 and 2 on the roof and read as a
// spreading fire. (Restated by spec 065: a burnt house no longer leaves an empty lot but a charred house, which keeps its
// block's streets; Game/RuinsAndDustGameTests.cs checks it and names the person's check of its look.)

/// <summary>Spec 042 AC-19 and AC-20. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec042_emergency_clock.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class EmergencyClockGameTests
{
    private const string CheckScript = "res://tests/godot/spec042_emergency_clock.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC19_at_1x_the_marker_on_0_0_is_at_scale_1_until_4_clock_seconds_after_StartFire_and_at_scale_1_5_after_4() => Check();
    [Fact] public void AC19_at_1x_eight_clock_seconds_after_StartFire_the_marker_on_0_0_is_at_scale_2() => Check();
    [Fact] public void AC19_at_1x_the_house_on_0_0_stands_until_12_clock_seconds_after_StartFire_and_is_then_gone_from_Buildings_with_its_marker() => Check();
    [Fact] public void AC19_at_1x_after_the_house_burns_down_the_other_19_houses_are_the_same_nodes() => Check();
    [Fact] public void AC19_at_4x_the_house_on_0_0_stands_until_3_real_seconds_after_StartFire_and_is_then_gone() => Check();
    [Fact] public void AC19_while_the_clock_is_paused_for_5_real_seconds_nothing_burns_and_once_it_runs_again_the_marker_reaches_scale_1_5_after_4_clock_seconds() => Check();
    [Fact] public void AC20_a_crewed_fire_station_puts_the_fire_on_1_0_out_within_3_5_clock_seconds_and_the_house_stays() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(EmergencyClockGameTests), CheckScript);

    [Fact]
    public void The_emergency_clock_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
