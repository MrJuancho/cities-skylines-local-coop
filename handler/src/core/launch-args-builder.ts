export interface LaunchArgsInput {
  readonly windowWidth: number;
  readonly windowHeight: number;
  readonly manifestPath: string;
  readonly steamWorkshopEnabled: boolean;
}

export function buildLaunchArgs(input: LaunchArgsInput): string {
  const args: string[] = [
    "-popupwindow",
    `-screen-width ${Math.floor(input.windowWidth)}`,
    `-screen-height ${Math.floor(input.windowHeight)}`,
  ];

  if (!input.steamWorkshopEnabled) {
    args.push("--noWorkshop");
  }

  args.push(`-coop-manifest "${input.manifestPath}"`);
  return args.join(" ");
}
