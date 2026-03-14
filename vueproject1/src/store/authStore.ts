import { computed, ref } from "vue";
import { apiRequest } from "../services/http";
import type {
  AppearanceSettings,
  NotificationSettings,
  PrivacySettings,
  ThemeMode,
  UserProfile,
} from "../types";

interface AuthResponse {
  user: UserProfile;
}

const user = ref<UserProfile | null>(null);
const isInitialized = ref(false);

async function fetchMe() {
  try {
    user.value = await apiRequest<UserProfile | null>("/api/auth/session");
  } catch {
    user.value = null;
  } finally {
    isInitialized.value = true;
  }
}

async function refreshMe() {
  user.value = await apiRequest<UserProfile>("/api/users/me");
  return user.value;
}

async function login(payload: { login: string; password: string }) {
  const response = await apiRequest<AuthResponse>("/api/auth/login", {
    method: "POST",
    body: JSON.stringify(payload),
  });

  user.value = response.user;
  return response.user;
}

async function register(payload: {
  username: string;
  nickname: string;
  email: string;
  password: string;
}) {
  const response = await apiRequest<AuthResponse>("/api/auth/register", {
    method: "POST",
    body: JSON.stringify(payload),
  });

  user.value = response.user;
  return response.user;
}

async function logout() {
  await apiRequest("/api/auth/logout", { method: "POST" });
  user.value = null;
}

async function updateProfile(payload: {
  username: string;
  nickname: string;
  email: string;
  bio: string;
  avatar: string;
}) {
  const updated = await apiRequest<UserProfile>("/api/users/me/profile", {
    method: "PATCH",
    body: JSON.stringify(payload),
  });
  user.value = updated;
  return updated;
}

async function updateAppearance(theme: ThemeMode, appearance: AppearanceSettings) {
  const updated = await apiRequest<UserProfile>("/api/users/me/appearance", {
    method: "PATCH",
    body: JSON.stringify({ theme, appearance }),
  });
  user.value = updated;
  return updated;
}

async function updateNotifications(notifications: NotificationSettings) {
  const updated = await apiRequest<UserProfile>("/api/users/me/notifications", {
    method: "PATCH",
    body: JSON.stringify({ notifications }),
  });
  user.value = updated;
  return updated;
}

async function updatePrivacy(privacy: PrivacySettings) {
  const updated = await apiRequest<UserProfile>("/api/users/me/privacy", {
    method: "PATCH",
    body: JSON.stringify({ privacy }),
  });
  user.value = updated;
  return updated;
}

function applyPresence(userId: string, isOnline: boolean, lastSeen: string) {
  if (user.value?.id === userId) {
    user.value.isOnline = isOnline;
    user.value.lastSeen = lastSeen;
  }
}

export function useAuthStore() {
  return {
    user,
    isAuthenticated: computed(() => !!user.value),
    isInitialized,
    fetchMe,
    refreshMe,
    login,
    register,
    logout,
    updateProfile,
    updateAppearance,
    updateNotifications,
    updatePrivacy,
    applyPresence,
  };
}
