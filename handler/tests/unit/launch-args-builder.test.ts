import { describe, expect, it } from "vitest";
import { buildLaunchArgs } from "../../src/core/launch-args-builder";

describe("buildLaunchArgs", () => {
  it("emits popupwindow, resolution, quoted manifest path, and --noWorkshop by default", () => {
    const args = buildLaunchArgs({
      windowWidth: 960,
      windowHeight: 1080,
      manifestPath:
        "C:\\Users\\Player 1\\NucleusCoop\\Player1\\AppData\\Local\\Colossal Order\\Cities_Skylines\\coop-session.json",
      steamWorkshopEnabled: false,
    });

    expect(args).toBe(
      '-popupwindow -screen-width 960 -screen-height 1080 --noWorkshop -coop-manifest "C:\\Users\\Player 1\\NucleusCoop\\Player1\\AppData\\Local\\Colossal Order\\Cities_Skylines\\coop-session.json"'
    );
  });

  it("omits --noWorkshop when steamWorkshopEnabled is true", () => {
    const args = buildLaunchArgs({
      windowWidth: 1920,
      windowHeight: 1080,
      manifestPath: "C:\\Coop\\coop-session.json",
      steamWorkshopEnabled: true,
    });

    expect(args).toBe(
      '-popupwindow -screen-width 1920 -screen-height 1080 -coop-manifest "C:\\Coop\\coop-session.json"'
    );
    expect(args).not.toContain("--noWorkshop");
  });
});
