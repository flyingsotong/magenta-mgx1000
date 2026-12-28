namespace Mgx1000Bridge.Core;

/// <summary>
/// Canonical names for all 73 physical controls on the MOZA MGX1000 Instrument Panel
/// (VID 0x346E, PID 0x1304, HID Usage Page 0x09 Usages 1..73).
/// </summary>
public static class MgxControls
{
    private static readonly IReadOnlyDictionary<int, string> IdToNameMap = new Dictionary<int, string>
    {
        // Autopilot Strip
        [1]  = "AP",
        [2]  = "FD",
        [3]  = "HDG",
        [4]  = "ALT",
        [5]  = "NAV",
        [6]  = "VNV",
        [7]  = "APR",
        [8]  = "BC",
        [9]  = "VS",
        [10] = "NOSE_UP",
        [11] = "FLC",
        [12] = "NOSE_DN",

        // FMS / Navigation Buttons
        [13] = "DIRECT_TO",
        [14] = "MENU",
        [15] = "FPL",
        [16] = "PROC",
        [17] = "CLR",
        [18] = "ENT",

        // Bottom Softkeys
        [19] = "SOFTKEY_1",
        [20] = "SOFTKEY_2",
        [21] = "SOFTKEY_3",
        [22] = "SOFTKEY_4",
        [23] = "SOFTKEY_5",
        [24] = "SOFTKEY_6",
        [25] = "SOFTKEY_7",
        [26] = "SOFTKEY_8",
        [27] = "SOFTKEY_9",
        [28] = "SOFTKEY_10",
        [29] = "SOFTKEY_11",
        [30] = "SOFTKEY_12",

        // Swap & Volume
        [31] = "NAV_SWAP",
        [32] = "COM_SWAP",
        [33] = "NAV_VOL_DEC",
        [34] = "NAV_VOL_INC",
        [35] = "NAV_VOL_PUSH",
        [36] = "COM_VOL_DEC",
        [37] = "COM_VOL_INC",
        [38] = "COM_VOL_PUSH",

        // HDG Knob
        [39] = "HDG_DEC",
        [40] = "HDG_INC",
        [41] = "HDG_PUSH",

        // NAV Dual Concentric Knob
        [42] = "NAV_MHZ_DEC",
        [43] = "NAV_MHZ_INC",
        [44] = "NAV_KHZ_DEC",
        [45] = "NAV_KHZ_INC",
        [46] = "NAV_PUSH",

        // ALT Dual Concentric Knob
        [47] = "ALT_1000_DEC",
        [48] = "ALT_1000_INC",
        [49] = "ALT_100_DEC",
        [50] = "ALT_100_INC",
        [51] = "ALT_PUSH",

        // COM Dual Concentric Knob
        [52] = "COM_MHZ_DEC",
        [53] = "COM_MHZ_INC",
        [54] = "COM_KHZ_DEC",
        [55] = "COM_KHZ_INC",
        [56] = "COM_PUSH",

        // BARO / CRS Dual Concentric Knob
        [57] = "BARO_DEC",
        [58] = "BARO_INC",
        [59] = "CRS_DEC",
        [60] = "CRS_INC",
        [61] = "CRS_PUSH",

        // FMS Dual Concentric Knob
        [62] = "FMS_OUTER_DEC",
        [63] = "FMS_OUTER_INC",
        [64] = "FMS_INNER_DEC",
        [65] = "FMS_INNER_INC",
        [66] = "FMS_PUSH",

        // 7-Way RANGE / PAN Joystick
        [67] = "RANGE_DEC",
        [68] = "RANGE_INC",
        [69] = "PAN_LEFT",
        [70] = "PAN_RIGHT",
        [71] = "PAN_UP",
        [72] = "PAN_DOWN",
        [73] = "PAN_PUSH",
    };

    public static string NameOf(int buttonId) =>
        IdToNameMap.TryGetValue(buttonId, out var name) ? name : $"BUTTON_{buttonId}";
}
