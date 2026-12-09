"use client";

import { useSyncExternalStore } from "react";
import { VirixaApp } from "./virixa-app";

const subscribe = () => () => {};
const clientSnapshot = () => true;
const serverSnapshot = () => false;

export function AppShellClient() {
  const mounted = useSyncExternalStore(subscribe, clientSnapshot, serverSnapshot);
  return mounted ? <VirixaApp /> : null;
}
