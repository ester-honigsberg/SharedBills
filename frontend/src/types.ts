export type Page = "dashboard" | "partners" | "emails" | "settings" | "agent";

export type Partner = {
  id: number;
  name: string;
  email: string | null;
  isPrimary: boolean;
  isActive: boolean;
  bankDetails: string | null;
};

export type PartnerInput = Omit<Partner, "id">;

export type UtilityType = "electricity" | "water";

// ערכי MeterType בשרת
export const METER_TYPE: Record<UtilityType, number> = {
  electricity: 1,
  water: 2,
};

export const UTILITY_LABEL: Record<UtilityType, string> = {
  electricity: "חשמל",
  water: "מים",
};

export type MeterReading = {
  id: number;
  partnerId: number;
  meterType: number;
  previousReadingDate: string;
  currentReadingDate: string;
  previousReading: number;
  currentReading: number;
  consumption: number;
  // המונה הוחלף בתחילת התקופה
  isMeterReplacement: boolean;
  createdAtUtc: string;
};

export type MeterReadingRequest = {
  partnerId: number;
  meterType: number;
  previousReadingDate: string;
  currentReadingDate: string;
  previousReading: number;
  currentReading: number;
  isMeterReplacement: boolean;
};

// חישוב שמור או תצוגה מקדימה (id = 0 בתצוגה מקדימה)
export type Calculation = {
  id: number;
  partnerId: number;
  meterType: number;
  previousReadingDate: string;
  currentReadingDate: string;
  previousReading: number;
  currentReading: number;
  days: number;
  sharedWaterDifference: number;
  vatRate: number;
  electricityPricePerKwh: number;
  electricityFixedDistributionPrice: number;
  electricityFixedSupplyPrice: number;
  electricityKvaPrice: number;
  electricityKvaQuantity: number;
  waterPricePerCubicMeter: number;
  partnerCountForAllocation: number;
  consumptionAmount: number;
  fixedAmount: number;
  kvaAmount: number;
  subtotalBeforeVat: number;
  vatAmount: number;
  totalAmount: number;
  calculatedAtUtc: string;
};

export type CalculationSaveResult = {
  calculation: Calculation;
  // null כשלא התבקש דוח מייל
  emails: { queued: number; skippedNoEmail: string[] } | null;
};

// ===== תור המיילים =====
export const EMAIL_STATUS = { pending: 1, sent: 2, failed: 3 } as const;

export type EmailStatus = (typeof EMAIL_STATUS)[keyof typeof EMAIL_STATUS];

export type EmailMessage = {
  id: number;
  toEmail: string;
  subject: string;
  status: EmailStatus;
  attempts: number;
  lastError: string | null;
  createdAtUtc: string;
  sentAtUtc: string | null;
};

export type SendNowResult = {
  sent: number;
  stillPending: number;
  info: string | null;
};

// ===== העוזר החכם =====
export type AgentStatus = { configured: boolean; model: string };

export type AgentStep = { tool: string; isError: boolean };

export type AgentPendingApproval = {
  toolUseId: string;
  tool: string;
  description: string;
};

export type AgentTurn = {
  conversationId: string;
  text: string | null;
  steps: AgentStep[];
  pendingApprovals: AgentPendingApproval[];
};
