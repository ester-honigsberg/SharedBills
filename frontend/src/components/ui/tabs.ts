import { Droplets, Zap, type LucideIcon } from "lucide-react";
import { UTILITY_LABEL, type UtilityType } from "../../types";

export type SegmentedTab<T extends string> = {
  value: T;
  label: string;
  icon: LucideIcon;
  /** ערכת הצבעים של הלשונית (חשמל/מים/כללי). */
  utility?: UtilityType | "general";
};

export const UTILITY_TABS: readonly SegmentedTab<UtilityType>[] = [
  { value: "electricity", label: UTILITY_LABEL.electricity, icon: Zap, utility: "electricity" },
  { value: "water", label: UTILITY_LABEL.water, icon: Droplets, utility: "water" },
];
