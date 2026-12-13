export interface ProtoInputConfigInput {
  readonly controllerXInputEnabled: boolean;
}

export interface ProtoInputProfile {
  readonly supportsMultipleKeyboardsAndMice: boolean;
  readonly injectRuntimeEasyHookMethod: boolean;
  readonly focusHooks: boolean;
  readonly getCursorPosHook: boolean;
  readonly setCursorPosHook: boolean;
  readonly drawFakeCursor: boolean;
  readonly rawInputFilter: boolean;
  readonly mouseActivateFilter: boolean;
  readonly registerRawInputHook: boolean;
  readonly xinputHook: boolean;
  readonly hookXInputEnabled: boolean;
}

export function buildProtoInputProfile(
  input: ProtoInputConfigInput
): ProtoInputProfile {
  const enableXInput = Boolean(input.controllerXInputEnabled);

  return {
    supportsMultipleKeyboardsAndMice: true,
    injectRuntimeEasyHookMethod: true,
    focusHooks: true,
    getCursorPosHook: true,
    setCursorPosHook: true,
    drawFakeCursor: true,
    rawInputFilter: true,
    mouseActivateFilter: true,
    registerRawInputHook: true,
    xinputHook: enableXInput,
    hookXInputEnabled: enableXInput,
  };
}
