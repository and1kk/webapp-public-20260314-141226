<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { useRouter } from "vue-router";
import { useAuthStore } from "../store/authStore";
import type {
  AppearanceSettings,
  MessagePermission,
  ThemeMode,
  VisibilityMode,
} from "../types";
import { applyAppearanceToDom, getDefaultAppearance, normalizeAppearance } from "../utils/theme";

const router = useRouter();
const auth = useAuthStore();

const section = ref<"profile" | "appearance" | "notifications" | "privacy">("profile");
const loading = ref(false);
const error = ref("");
const success = ref("");

const profileForm = ref({
  username: "",
  nickname: "",
  email: "",
  bio: "",
  avatar: "",
});

const appearanceMode = ref<ThemeMode>("light");
const appearanceForm = ref<AppearanceSettings>(getDefaultAppearance("light"));

const notificationsForm = ref({
  soundEnabled: true,
  muteChats: false,
});

const privacyForm = ref<{
  lastSeenVisibility: VisibilityMode;
  whoCanMessage: MessagePermission;
  profileVisibility: VisibilityMode;
}>({
  lastSeenVisibility: "everyone",
  whoCanMessage: "everyone",
  profileVisibility: "everyone",
});

const currentUser = computed(() => auth.user.value);

function hydrateForms() {
  if (!currentUser.value) {
    return;
  }

  profileForm.value = {
    username: currentUser.value.username,
    nickname: currentUser.value.nickname,
    email: currentUser.value.email,
    bio: currentUser.value.bio ?? "",
    avatar: currentUser.value.avatar ?? "",
  };

  appearanceMode.value = currentUser.value.theme;
  appearanceForm.value = normalizeAppearance(currentUser.value.appearance);

  notificationsForm.value = {
    soundEnabled: currentUser.value.notifications.soundEnabled,
    muteChats: currentUser.value.notifications.muteChats,
  };

  privacyForm.value = {
    lastSeenVisibility: currentUser.value.privacy.lastSeenVisibility,
    whoCanMessage: currentUser.value.privacy.whoCanMessage,
    profileVisibility: currentUser.value.privacy.profileVisibility,
  };
}

async function bootstrap() {
  if (!auth.isInitialized.value) {
    await auth.fetchMe();
  }

  if (!auth.user.value) {
    await router.push("/login");
    return;
  }

  hydrateForms();
  applyAppearanceToDom(appearanceMode.value, appearanceForm.value);
}

function setMessage(type: "error" | "success", text: string) {
  if (type === "error") {
    error.value = text;
    success.value = "";
    return;
  }
  success.value = text;
  error.value = "";
}

async function saveProfile() {
  if (!currentUser.value) {
    return;
  }

  loading.value = true;
  try {
    await auth.updateProfile(profileForm.value);
    setMessage("success", "Profile updated.");
  } catch (e) {
    setMessage("error", e instanceof Error ? e.message : "Failed to update profile.");
  } finally {
    loading.value = false;
  }
}

async function saveAppearance() {
  loading.value = true;
  try {
    await auth.updateAppearance(appearanceMode.value, appearanceForm.value);
    applyAppearanceToDom(appearanceMode.value, appearanceForm.value);
    setMessage("success", "Appearance updated.");
  } catch (e) {
    setMessage("error", e instanceof Error ? e.message : "Failed to update appearance.");
  } finally {
    loading.value = false;
  }
}

async function saveNotifications() {
  loading.value = true;
  try {
    await auth.updateNotifications(notificationsForm.value);
    setMessage("success", "Notification settings updated.");
  } catch (e) {
    setMessage("error", e instanceof Error ? e.message : "Failed to update notifications.");
  } finally {
    loading.value = false;
  }
}

async function savePrivacy() {
  loading.value = true;
  try {
    await auth.updatePrivacy(privacyForm.value);
    setMessage("success", "Privacy settings updated.");
  } catch (e) {
    setMessage("error", e instanceof Error ? e.message : "Failed to update privacy settings.");
  } finally {
    loading.value = false;
  }
}

function applyPresetTheme(mode: ThemeMode) {
  appearanceMode.value = mode;
  if (mode !== "custom") {
    appearanceForm.value = getDefaultAppearance(mode);
  }
  applyAppearanceToDom(appearanceMode.value, appearanceForm.value);
}

watch(
  () => appearanceForm.value,
  () => {
    applyAppearanceToDom(appearanceMode.value, appearanceForm.value);
  },
  { deep: true },
);

void bootstrap();
</script>

<template>
  <div class="settings-layout">
    <aside class="menu">
      <h2>Settings</h2>
      <button :class="{ active: section === 'profile' }" @click="section = 'profile'">Profile</button>
      <button :class="{ active: section === 'appearance' }" @click="section = 'appearance'">Appearance</button>
      <button :class="{ active: section === 'notifications' }" @click="section = 'notifications'">
        Notifications
      </button>
      <button :class="{ active: section === 'privacy' }" @click="section = 'privacy'">Privacy</button>
      <button class="back-btn" @click="router.push('/chat')">Back to chats</button>
    </aside>

    <main class="content">
      <header class="content-head">
        <h1>Account Settings</h1>
        <p>Configure your profile, appearance, notifications and privacy.</p>
      </header>

      <section v-if="section === 'profile'" class="panel">
        <h3>Profile</h3>
        <div class="form-grid">
          <label>
            <span>Avatar URL</span>
            <input v-model.trim="profileForm.avatar" />
          </label>
          <label>
            <span>Nickname</span>
            <input v-model.trim="profileForm.nickname" />
          </label>
          <label>
            <span>Username</span>
            <input v-model.trim="profileForm.username" />
          </label>
          <label>
            <span>Email</span>
            <input v-model.trim="profileForm.email" type="email" />
          </label>
          <label class="wide">
            <span>Bio</span>
            <textarea v-model.trim="profileForm.bio" rows="4"></textarea>
          </label>
        </div>
        <button class="save-btn" :disabled="loading" @click="saveProfile">Save profile</button>
      </section>

      <section v-if="section === 'appearance'" class="panel">
        <h3>Appearance</h3>
        <div class="theme-modes">
          <button :class="{ active: appearanceMode === 'light' }" @click="applyPresetTheme('light')">Light</button>
          <button :class="{ active: appearanceMode === 'dark' }" @click="applyPresetTheme('dark')">Dark</button>
          <button :class="{ active: appearanceMode === 'custom' }" @click="applyPresetTheme('custom')">
            Custom
          </button>
        </div>

        <div class="form-grid">
          <label><span>Primary color</span><input v-model="appearanceForm.primaryColor" type="color" /></label>
          <label><span>Accent color</span><input v-model="appearanceForm.accentColor" type="color" /></label>
          <label><span>Background</span><input v-model="appearanceForm.backgroundColor" type="color" /></label>
          <label><span>Sidebar</span><input v-model="appearanceForm.sidebarColor" type="color" /></label>
          <label><span>Chat bg</span><input v-model="appearanceForm.chatBackground" type="color" /></label>
          <label><span>Outgoing bubble</span><input v-model="appearanceForm.outgoingBubbleColor" type="color" /></label>
          <label><span>Incoming bubble</span><input v-model="appearanceForm.incomingBubbleColor" type="color" /></label>
          <label><span>Text color</span><input v-model="appearanceForm.textColor" type="color" /></label>
          <label><span>Muted text</span><input v-model="appearanceForm.mutedTextColor" type="color" /></label>
          <label>
            <span>Font scale (0.85 - 1.35)</span>
            <input v-model.number="appearanceForm.fontScale" min="0.85" max="1.35" step="0.01" type="range" />
          </label>
          <label>
            <span>Radius (6 - 28)</span>
            <input v-model.number="appearanceForm.radius" min="6" max="28" step="1" type="range" />
          </label>
        </div>

        <button class="save-btn" :disabled="loading" @click="saveAppearance">Save appearance</button>
      </section>

      <section v-if="section === 'notifications'" class="panel">
        <h3>Notifications</h3>
        <label class="switch">
          <input v-model="notificationsForm.soundEnabled" type="checkbox" />
          <span>Enable sound</span>
        </label>
        <label class="switch">
          <input v-model="notificationsForm.muteChats" type="checkbox" />
          <span>Mute all chats</span>
        </label>
        <button class="save-btn" :disabled="loading" @click="saveNotifications">Save notifications</button>
      </section>

      <section v-if="section === 'privacy'" class="panel">
        <h3>Privacy</h3>
        <div class="form-grid">
          <label>
            <span>Last seen visibility</span>
            <select v-model="privacyForm.lastSeenVisibility">
              <option value="everyone">Everyone</option>
              <option value="contacts">Contacts</option>
              <option value="nobody">Nobody</option>
            </select>
          </label>
          <label>
            <span>Who can message</span>
            <select v-model="privacyForm.whoCanMessage">
              <option value="everyone">Everyone</option>
              <option value="contacts">Contacts</option>
            </select>
          </label>
          <label>
            <span>Profile visibility</span>
            <select v-model="privacyForm.profileVisibility">
              <option value="everyone">Everyone</option>
              <option value="contacts">Contacts</option>
              <option value="nobody">Nobody</option>
            </select>
          </label>
        </div>
        <button class="save-btn" :disabled="loading" @click="savePrivacy">Save privacy</button>
      </section>

      <p v-if="error" class="error">{{ error }}</p>
      <p v-if="success" class="success">{{ success }}</p>
    </main>
  </div>
</template>

<style scoped>
.settings-layout {
  min-height: 100vh;
  display: grid;
  grid-template-columns: 300px minmax(0, 1fr);
  gap: 1rem;
  padding: 1rem;
}

.menu {
  border: 1px solid var(--line-color);
  background: var(--sidebar-bg);
  border-radius: calc(var(--radius) + 10px);
  padding: 1rem;
  display: grid;
  gap: 0.6rem;
  align-content: start;
  position: sticky;
  top: 1rem;
  max-height: calc(100vh - 2rem);
}

.menu h2 {
  margin: 0 0 0.35rem;
}

.menu button {
  border: 1px solid var(--line-color);
  border-radius: calc(var(--radius) - 1px);
  background: var(--surface-2);
  color: var(--text-color);
  text-align: left;
  padding: 0.72rem 0.84rem;
  cursor: pointer;
  font-weight: 650;
}

.menu button:hover {
  border-color: color-mix(in srgb, var(--primary-color) 40%, var(--line-color));
  background: color-mix(in srgb, var(--primary-color) 10%, var(--surface-2));
}

.menu button.active {
  border-color: color-mix(in srgb, var(--primary-color) 56%, var(--line-color));
  background: color-mix(in srgb, var(--primary-color) 19%, var(--surface-2));
}

.back-btn {
  margin-top: 0.9rem;
}

.content {
  border: 1px solid var(--line-color);
  background: var(--surface-color);
  border-radius: calc(var(--radius) + 10px);
  padding: 1rem;
}

.content-head h1 {
  margin: 0;
}

.content-head p {
  margin: 0.45rem 0 1rem;
  color: var(--muted-color);
}

.panel {
  border: 1px solid var(--line-color);
  border-radius: calc(var(--radius) + 2px);
  background: var(--surface-2);
  padding: 0.92rem;
}

.panel h3 {
  margin: 0 0 0.8rem;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 0.72rem;
}

.wide {
  grid-column: 1 / -1;
}

label {
  display: grid;
  gap: 0.36rem;
}

label span {
  color: var(--muted-color);
  font-size: 0.84rem;
}

input,
textarea,
select {
  border: 1px solid var(--line-color);
  border-radius: calc(var(--radius) - 3px);
  background: var(--surface-color);
  color: var(--text-color);
  padding: 0.66rem 0.76rem;
}

input::placeholder,
textarea::placeholder {
  color: color-mix(in srgb, var(--muted-color) 84%, transparent);
}

input:focus,
textarea:focus,
select:focus {
  outline: none;
  border-color: color-mix(in srgb, var(--primary-color) 65%, var(--line-color));
  box-shadow: 0 0 0 3px color-mix(in srgb, var(--primary-color) 24%, transparent);
}

input[type="color"] {
  min-height: 42px;
  padding: 0.25rem;
}

input[type="range"] {
  accent-color: var(--primary-color);
}

.theme-modes {
  display: flex;
  gap: 0.52rem;
  margin-bottom: 0.84rem;
}

.theme-modes button {
  border: 1px solid var(--line-color);
  border-radius: calc(var(--radius) - 2px);
  background: var(--surface-color);
  color: var(--text-color);
  padding: 0.52rem 0.78rem;
  font-weight: 700;
  cursor: pointer;
}

.theme-modes button:hover {
  border-color: color-mix(in srgb, var(--primary-color) 42%, var(--line-color));
}

.theme-modes button.active {
  border-color: color-mix(in srgb, var(--primary-color) 56%, var(--line-color));
  background: color-mix(in srgb, var(--primary-color) 20%, var(--surface-2));
}

.switch {
  display: flex;
  align-items: center;
  gap: 0.56rem;
  margin: 0.52rem 0;
}

.save-btn {
  margin-top: 0.95rem;
  border: 0;
  border-radius: var(--radius);
  background: linear-gradient(135deg, var(--primary-color) 0%, var(--accent-color) 100%);
  color: var(--primary-contrast);
  font-weight: 700;
  padding: 0.76rem 1rem;
  cursor: pointer;
}

.save-btn:disabled {
  opacity: 0.72;
  cursor: not-allowed;
}

.error,
.success {
  margin: 0.82rem 0 0;
  padding: 0.66rem 0.78rem;
  border-radius: calc(var(--radius) - 4px);
}

.error {
  color: var(--danger-color);
  background: color-mix(in srgb, var(--danger-color) 17%, transparent);
}

.success {
  color: color-mix(in srgb, #8ef0b6 68%, #0f5132);
  background: color-mix(in srgb, #2bab62 24%, transparent);
}

@media (max-width: 980px) {
  .settings-layout {
    grid-template-columns: 1fr;
  }

  .menu {
    position: static;
    max-height: unset;
  }
}

@media (max-width: 700px) {
  .form-grid {
    grid-template-columns: 1fr;
  }
}
</style>

