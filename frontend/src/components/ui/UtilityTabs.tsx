import type { UtilityType } from "../../types";
import { UTILITY_TABS, type SegmentedTab } from "./tabs";

type SegmentedTabsProps<T extends string> = {
  tabs: readonly SegmentedTab<T>[];
  value: T;
  onChange: (value: T) => void;
  label: string;
};

/** סרגל לשוניות אחיד (קריאות, תעריפים). */
export function SegmentedTabs<T extends string>({ tabs, value, onChange, label }: SegmentedTabsProps<T>) {
  return (
    <div className="segmented" role="tablist" aria-label={label}>
      {tabs.map(({ value: tabValue, label: tabLabel, icon: Icon, utility }) => (
        <button
          key={tabValue}
          type="button"
          role="tab"
          data-utility={utility}
          aria-selected={value === tabValue}
          className="segmented-tab"
          onClick={() => onChange(tabValue)}
        >
          <Icon size={17} aria-hidden="true" />
          {tabLabel}
        </button>
      ))}
    </div>
  );
}

type UtilityTabsProps = {
  value: UtilityType;
  onChange: (utility: UtilityType) => void;
};

/** בורר בין חשמל למים. */
export function UtilityTabs({ value, onChange }: UtilityTabsProps) {
  return <SegmentedTabs tabs={UTILITY_TABS} value={value} onChange={onChange} label="סוג מונה" />;
}
