"use client";

import { useEffect, useState } from "react";
import { VirixaApp } from "./virixa-app";

export function AppShellClient() {
  const [mounted, setMounted] = useState(false);

  useEffect(() => {
    setMounted(true);
  }, []);

  if (!mounted) {
    return null;
  }

  return <VirixaApp />;
}
