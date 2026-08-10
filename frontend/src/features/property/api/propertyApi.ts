import apiClient from '@/lib/axios';
import type { BedStatus, PropertyStatus, RoomStatus, RoomType } from './property.types';

// ── Types ────────────────────────────────────────────────────────────────────

export interface PropertySummary {
  id: string;
  name: string;
  city: string;
  state: string;
  totalFloors: number;
  status: PropertyStatus;
  isActive: boolean;
  createdAt: string;
  occupiedBeds: number;
  totalBeds: number;
}

export interface BedDto {
  id: string;
  bedLabel: string;
  status: BedStatus;
  isAvailable: boolean;
  roomId: string;
  propertyId: string;
  roomNumber?: string;
}

export interface RoomSummary {
  id: string;
  roomNumber: string;
  roomType: RoomType;
  capacity: number;
  monthlyRent: number;
  status: RoomStatus;
  occupiedBeds: number;
  availableBeds: number;
  beds?: BedDto[];
}

export interface FloorDto {
  id: string;
  floorNumber: number;
  floorName: string;
  propertyId: string;
  roomCount: number;
  rooms: RoomSummary[] | null;
}

export interface PropertyDetail extends PropertySummary {
  address: string;
  pinCode: string;
  contactPhone: string | null;
  description: string | null;
  floors: FloorDto[];
}

export interface PagedProperties {
  items: PropertySummary[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}


// ── API ──────────────────────────────────────────────────────────────────────

const BASE = '/v1/properties';

export const propertyApi = {
  // Properties
  list: (params?: { page?: number; pageSize?: number; city?: string; status?: string }) =>
    apiClient.get<any>(BASE, { params }).then(r => r.data as PagedProperties),

  getById: (id: string) =>
    apiClient.get<any>(`${BASE}/${id}`).then(r => r.data as PropertyDetail),

  create: (body: {
    name: string; address: string; city: string; state: string;
    pinCode: string; totalFloors: number; contactPhone?: string; description?: string;
  }) => apiClient.post<any>(BASE, body).then(r => r.data as PropertySummary),

  update: (id: string, body: {
    name: string; address: string; city: string; state: string;
    pinCode: string; totalFloors: number; contactPhone?: string; description?: string;
  }) => apiClient.put<any>(`${BASE}/${id}`, body).then(r => r.data as PropertySummary),

  archive: (id: string) =>
    apiClient.delete(`${BASE}/${id}`),

  getAvailableBeds: (id: string) =>
    apiClient.get<any>(`${BASE}/${id}/available-beds`).then(r => r.data as BedDto[]),

  // Floors
  createFloor: (propertyId: string, body: { floorNumber: number; floorName: string }) =>
    apiClient.post<any>(`${BASE}/${propertyId}/floors`, body).then(r => r.data as FloorDto),

  // Rooms
  createRoom: (propertyId: string, floorId: string, body: {
    roomNumber: string; roomType: string; capacity: number; monthlyRent: number; amenities?: string;
  }) => apiClient.post<any>(`${BASE}/${propertyId}/floors/${floorId}/rooms`, body).then(r => r.data as RoomSummary),

  getRoomsByFloor: (propertyId: string, floorId: string) =>
    apiClient.get<any>(`${BASE}/${propertyId}/floors/${floorId}/rooms`).then(r => r.data as RoomSummary[]),

  updateRoom: (roomId: string, body: {
    roomNumber: string; roomType: string; capacity: number; monthlyRent: number; amenities?: string;
  }) => apiClient.put<any>(`${BASE}/rooms/${roomId}`, body).then(r => r.data as RoomSummary),

  // Beds
  createBed: (roomId: string, body: { propertyId: string; bedLabel: string }) =>
    apiClient.post<any>(`${BASE}/rooms/${roomId}/beds`, body).then(r => r.data as BedDto),
};
