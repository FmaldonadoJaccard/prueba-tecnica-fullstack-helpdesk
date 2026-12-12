import { ParamMap, Params } from '@angular/router';
import { TicketPriority, TicketQuery, TicketStatus } from '../../core/models/ticket.models';

export const TICKET_STATUSES: TicketStatus[] = ['Open', 'InProgress', 'Resolved', 'Closed'];
export const TICKET_PRIORITIES: TicketPriority[] = ['Low', 'Medium', 'High', 'Critical'];
export const PAGE_SIZES = [10, 20, 50];

export function isStatus(value: string | null): value is TicketStatus {
  return TICKET_STATUSES.includes(value as TicketStatus);
}

export function isPriority(value: string | null): value is TicketPriority {
  return TICKET_PRIORITIES.includes(value as TicketPriority);
}

/** Lee la URL y devuelve una consulta válida (ignora valores raros). */
export function parseQuery(params: ParamMap): TicketQuery {
  const status = params.get('status');
  const priority = params.get('priority');
  const search = params.get('q')?.trim();
  const page = Number(params.get('page'));
  const pageSize = Number(params.get('pageSize'));

  return {
    page: Number.isInteger(page) && page >= 1 ? page : 1,
    pageSize: PAGE_SIZES.includes(pageSize) ? pageSize : 10,
    sortBy: 'createdAt',
    descending: params.get('order') !== 'asc',
    status: isStatus(status) ? status : undefined,
    priority: isPriority(priority) ? priority : undefined,
    q: search ? search : undefined,
  };
}

/** Convierte la consulta en query params; null = no aparece en la URL. */
export function toQueryParams(query: TicketQuery): Params {
  return {
    status: query.status ?? null,
    priority: query.priority ?? null,
    q: query.q ?? null,
    order: query.descending ? null : 'asc',
    page: query.page > 1 ? query.page : null,
    pageSize: query.pageSize !== 10 ? query.pageSize : null,
  };
}