import apiClient from '@/lib/axios';
import type { ComplaintPriority, ComplaintStatus } from './complaint.types';

export interface ComplaintNoteDto {
    id: string;
    complaintId: string;
    staffId: string;
    staffName: string;
    noteText: string;
    isInternalOnly: boolean;
    createdAt: string;
}

export interface ComplaintFeedbackDto {
    id: string;
    complaintId: string;
    rating: number;
    comments: string | null;
    createdAt: string;
}

export interface ComplaintDto {
    id: string;
    complaintNumber: string;
    title: string;
    description: string;
    category: string;
    priority: ComplaintPriority;
    status: ComplaintStatus;
    residentId: string;
    residentName: string;
    propertyId: string;
    propertyName: string;
    assignedStaffId: string | null;
    assignedStaffName: string | null;
    resolutionSummary: string | null;
    resolvedAt: string | null;
    slaExpirationDate: string;
    createdAt: string;
    notes: ComplaintNoteDto[];
    feedback: ComplaintFeedbackDto | null;
}

export interface ComplaintStatsDto {
    total: number;
    new: number;
    assigned: number;
    inProgress: number;
    resolved: number;
    closed: number;
    escalated: number;
    critical: number;
}

export interface PagedComplaintsResult {
    items: ComplaintDto[];
    totalCount: number;
    page: number;
    pageSize: number;
    totalPages: number;
}

export interface CreateComplaintPayload {
    title: string;
    description: string;
    category: string;
    propertyId: string;
    priority: ComplaintPriority;
    residentId?: string | null;
}

export interface AssignComplaintPayload {
    staffId: string;
    priority: ComplaintPriority;
}

export interface UpdateComplaintStatusPayload {
    status: ComplaintStatus;
    resolutionSummary?: string | null;
}

export interface AddComplaintNotePayload {
    noteText: string;
    isInternalOnly: boolean;
}

export interface SubmitComplaintFeedbackPayload {
    rating: number;
    comments?: string | null;
}

const BASE = '/v1/complaints';

export const complaintApi = {
    list: (params?: {
        page?: number;
        pageSize?: number;
        propertyId?: string;
        residentId?: string;
        status?: string;
    }) =>
        apiClient.get<any>(BASE, { params }).then((r) => r.data as PagedComplaintsResult),

    getById: (id: string) =>
        apiClient.get<any>(`${BASE}/${id}`).then((r) => r.data as ComplaintDto),

    getDashboard: (params?: { propertyId?: string }) =>
        apiClient.get<any>(`${BASE}/dashboard`, { params }).then((r) => r.data as ComplaintStatsDto),

    create: (body: CreateComplaintPayload) =>
        apiClient.post<any>(BASE, body).then((r) => r.data as ComplaintDto),

    assign: (id: string, body: AssignComplaintPayload) =>
        apiClient.post<any>(`${BASE}/${id}/assign`, body).then((r) => r.data),

    updateStatus: (id: string, body: UpdateComplaintStatusPayload) =>
        apiClient.patch<any>(`${BASE}/${id}/status`, body).then((r) => r.data),

    addNote: (id: string, body: AddComplaintNotePayload) =>
        apiClient.post<any>(`${BASE}/${id}/notes`, body).then((r) => r.data as ComplaintNoteDto),

    submitFeedback: (id: string, body: SubmitComplaintFeedbackPayload) =>
        apiClient.post<any>(`${BASE}/${id}/feedback`, body).then((r) => r.data as ComplaintFeedbackDto),
};
