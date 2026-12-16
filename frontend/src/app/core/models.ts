export const TICKET_PRIORITIES = ["Low", "Medium", "High", "Critical"] as const;
export type Priority = (typeof TICKET_PRIORITIES)[number];

export const TICKET_STATUSES = [
  "Open",
  "InProgress",
  "Resolved",
  "Closed",
] as const;
export type TicketStatus = (typeof TICKET_STATUSES)[number];

export const DEFAULT_TICKET_PRIORITY: Priority = "Medium";

export const TICKET_FIELD_LIMITS = {
  titleMinLength: 5,
  titleMaxLength: 120,
  descriptionMinLength: 10,
  descriptionMaxLength: 2000,
  commentMinLength: 2,
  commentMaxLength: 1000,
} as const;
export interface Ticket {
  id: string;
  title: string;
  description: string;
  priority: Priority;
  status: TicketStatus;
  createdAt: string;
  updatedAt: string;
  createdBy: string;
  createdByUserId: string | null;
}
export interface Comment {
  id: string;
  ticketId: string;
  text: string;
  createdAt: string;
  createdBy: string;
  createdByUserId: string | null;
}
export interface Page<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
}
