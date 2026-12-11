export type TicketStatus = 'Open' | 'InProgress' | 'Resolved' | 'Closed';
export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';

export interface TicketListItem {
  id: number;
  title: string;
  priority: TicketPriority;
  status: TicketStatus;
  createdAt: string;
  createdByName: string;
  commentCount: number;
}

export interface TicketDetail {
  id: number;
  title: string;
  description: string;
  priority: TicketPriority;
  status: TicketStatus;
  createdAt: string;
  updatedAt: string | null;
  createdBy: number;
  createdByName: string;
  allowedNextStatuses: TicketStatus[];
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface TicketQuery {
  status?: TicketStatus;
  priority?: TicketPriority;
  q?: string;
  page: number;
  pageSize: number;
  sortBy: 'createdAt' | 'priority' | 'status' | 'title';
  descending: boolean;
}

export interface CreateTicketRequest {
  title: string;
  description: string;
  priority: TicketPriority;
}

export type UpdateTicketRequest = CreateTicketRequest;

export interface ChangeStatusRequest {
  status: TicketStatus;
}

export interface TicketComment {
  id: number;
  ticketId: number;
  text: string;
  createdAt: string;
  createdBy: number;
  createdByName: string;
}

export interface CreateCommentRequest {
  text: string;
}

export const STATUS_LABELS: Record<TicketStatus, string> = {
  Open: 'Abierto',
  InProgress: 'En progreso',
  Resolved: 'Resuelto',
  Closed: 'Cerrado',
};

export const PRIORITY_LABELS: Record<TicketPriority, string> = {
  Low: 'Baja',
  Medium: 'Media',
  High: 'Alta',
  Critical: 'Crítica',
};