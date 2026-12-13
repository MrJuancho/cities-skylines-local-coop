import { describe, expect, it } from "vitest";
import { parseHandlerOptions, parsePlayerSlot } from "../../src/core/options-parser";
import { validatePort } from "../../src/core/port-validator";

describe("validatePort", () => {
  it("defaults to 4230 when input is missing or blank", () => {
    expect(validatePort(undefined)).toEqual({ ok: true, value: 4230 });
    expect(validatePort("")).toEqual({ ok: true, value: 4230 });
    expect(validatePort("   ")).toEqual({ ok: true, value: 4230 });
  });

  it("accepts valid integer ports within 1024..65535", () => {
    expect(validatePort(1024)).toEqual({ ok: true, value: 1024 });
    expect(validatePort("4235")).toEqual({ ok: true, value: 4235 });
    expect(validatePort(65535)).toEqual({ ok: true, value: 65535 });
  });

  it.each([0, 80, 1023, 65536, -1, 4230.5, "abc", "4230abc", true, {}])(
    "rejects invalid port value: %s",
    (rawPort) => {
      const result = validatePort(rawPort);
      expect(result.ok).toBe(false);
    }
  );
});

describe("parsePlayerSlot", () => {
  it("accepts strictly 0 or 1 (MaxPlayers = 2)", () => {
    expect(parsePlayerSlot(0)).toEqual({ ok: true, value: 0 });
    expect(parsePlayerSlot(1)).toEqual({ ok: true, value: 1 });
  });

  it.each([-1, 2, 3, 0.5, "0", null, undefined])(
    "rejects out-of-cap or non-integer slot: %s",
    (rawSlot) => {
      const result = parsePlayerSlot(rawSlot);
      expect(result.ok).toBe(false);
    }
  );
});

describe("parseHandlerOptions", () => {
  it("returns safe lean defaults when options dictionary is empty or undefined", () => {
    const result = parseHandlerOptions(undefined);
    expect(result).toEqual({
      ok: true,
      value: {
        steamWorkshopEnabled: false,
        hudScalePreset: "auto",
        mutePlayer2Audio: true,
        controllerXInputEnabled: false,
        localPort: 4230,
      },
    });
  });

  it("parses explicit Nucleus Context.Options values", () => {
    const result = parseHandlerOptions({
      SteamWorkshop: "Enabled",
      HudScalePreset: "Compact",
      MutePlayer2Audio: "Disabled",
      LocalPort: "4235",
    });

    expect(result).toEqual({
      ok: true,
      value: {
        steamWorkshopEnabled: true,
        hudScalePreset: "compact",
        mutePlayer2Audio: false,
        controllerXInputEnabled: false,
        localPort: 4235,
      },
    });
  });

  it("accepts Normal HUD preset case-insensitively and rejects unknown presets or bad ports", () => {
    const normal = parseHandlerOptions({ HudScalePreset: "normal" });
    expect(normal.ok).toBe(true);
    if (normal.ok) {
      expect(normal.value.hudScalePreset).toBe("normal");
    }

    const badPreset = parseHandlerOptions({ HudScalePreset: "UltraWide" });
    expect(badPreset.ok).toBe(false);

    const badPort = parseHandlerOptions({ LocalPort: "99999" });
    expect(badPort.ok).toBe(false);

    const badWorkshop = parseHandlerOptions({ SteamWorkshop: "Maybe" });
    expect(badWorkshop.ok).toBe(false);

    const badMute = parseHandlerOptions({ MutePlayer2Audio: "Loud" });
    expect(badMute.ok).toBe(false);
  });
});
