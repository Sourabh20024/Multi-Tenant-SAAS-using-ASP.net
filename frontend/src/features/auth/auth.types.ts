import type { User } from "@/store/auth.store";

export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
  errors?: string[];
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  user: {
    id: string;
    email: string;
    role: string;
    tenantId?: string;
    status: string;
  };
}

export interface UserProfileDto {
  id: string;
  email: string;
  firstName?: string;
  lastName?: string;
  fullName: string;
  phoneNumber?: string;
  profilePictureUrl?: string;
  role: string;
  tenantId?: string;
  isEmailVerified: boolean;
  status: string;
  lastLoginAt?: string;
}

export const toAuthUser = (user: AuthResponse["user"]): User => ({
  id: user.id,
  email: user.email,
  roles: [user.role],
  tenantId: user.tenantId,
});
