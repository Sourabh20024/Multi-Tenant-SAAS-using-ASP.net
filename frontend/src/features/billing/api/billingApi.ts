import apiClient from '@/lib/axios';
import type { InvoiceStatus, InvoiceItemType, PaymentStatus, PaymentMethod } from './billing.types';

export interface InvoiceItemDto {
    id: string;
    description: string;
    amount: number;
    quantity: number;
    type: InvoiceItemType;
}

export interface InvoiceDto {
    id: string;
    residentId: string;
    residentName: string;
    invoiceNumber: string;
    billingPeriodStart: string;
    billingPeriodEnd: string;
    issueDate: string;
    dueDate: string;
    subTotal: number;
    taxAmount: number;
    totalAmount: number;
    outstandingAmount: number;
    status: InvoiceStatus;
    items: InvoiceItemDto[];
    createdAt: string;
}

export interface PagedInvoicesResult {
    items: InvoiceDto[];
    totalCount: number;
    page: number;
    pageSize: number;
    totalPages: number;
}

export interface PaymentAllocationDto {
    id: string;
    invoiceId: string;
    invoiceNumber: string;
    amount: number;
}

export interface PaymentDto {
    id: string;
    residentId: string;
    residentName: string;
    amount: number;
    paymentMethod: PaymentMethod;
    transactionReference: string | null;
    status: PaymentStatus;
    date: string;
    allocations: PaymentAllocationDto[];
    createdAt: string;
}

export interface PagedPaymentsResult {
    items: PaymentDto[];
    totalCount: number;
    page: number;
    pageSize: number;
    totalPages: number;
}

export interface CreateInvoiceItemPayload {
    description: string;
    amount: number;
    quantity: number;
    type: InvoiceItemType;
}

export interface CreateInvoicePayload {
    residentId: string;
    billingPeriodStart: string;
    billingPeriodEnd: string;
    issueDate: string;
    dueDate: string;
    taxAmount: number;
    items: CreateInvoiceItemPayload[];
}

export interface RecordPaymentAllocationPayload {
    invoiceId: string;
    amount: number;
}

export interface RecordPaymentPayload {
    residentId: string;
    amount: number;
    paymentMethod: PaymentMethod;
    transactionReference?: string;
    date: string;
    allocations: RecordPaymentAllocationPayload[];
}

const BILLING_BASE = '/v1/billing';
const PAYMENTS_BASE = '/v1/payments';

export const billingApi = {
    listInvoices: (params?: {
        page?: number;
        pageSize?: number;
        residentId?: string;
        status?: string;
    }) =>
        apiClient.get<any>(BILLING_BASE, { params }).then((r) => r.data as PagedInvoicesResult),

    getInvoiceById: (id: string) =>
        apiClient.get<any>(`${BILLING_BASE}/${id}`).then((r) => r.data as InvoiceDto),

    createInvoice: (body: CreateInvoicePayload) =>
        apiClient.post<any>(BILLING_BASE, body).then((r) => r.data as InvoiceDto),

    approveInvoice: (id: string) =>
        apiClient.post<any>(`${BILLING_BASE}/${id}/approve`).then((r) => r.data as InvoiceDto),

    cancelInvoice: (id: string) =>
        apiClient.post<any>(`${BILLING_BASE}/${id}/cancel`).then((r) => r.data as InvoiceDto),
};

export const paymentsApi = {
    listPayments: (params?: {
        page?: number;
        pageSize?: number;
        residentId?: string;
        status?: string;
    }) =>
        apiClient.get<any>(PAYMENTS_BASE, { params }).then((r) => r.data as PagedPaymentsResult),

    getPaymentById: (id: string) =>
        apiClient.get<any>(`${PAYMENTS_BASE}/${id}`).then((r) => r.data as PaymentDto),

    recordPayment: (body: RecordPaymentPayload) =>
        apiClient.post<any>(PAYMENTS_BASE, body).then((r) => r.data as PaymentDto),
};
