<script setup lang="ts">
import { computed, ref } from "vue";
import { useRouter } from "vue-router";
import { useAuthStore } from "../store/authStore";

const props = defineProps<{ mode: "login" | "register" }>();
const auth = useAuthStore();
const router = useRouter();

const loginForm = ref({
  login: "",
  password: "",
});

const registerForm = ref({
  username: "",
  nickname: "",
  email: "",
  password: "",
  confirmPassword: "",
});

const loading = ref(false);
const error = ref("");

const isLogin = computed(() => props.mode === "login");

function validateRegisterForm() {
  if (registerForm.value.username.trim().length < 3) {
    throw new Error("Username must contain at least 3 characters.");
  }

  if (registerForm.value.nickname.trim().length < 2) {
    throw new Error("Nickname must contain at least 2 characters.");
  }

  const email = registerForm.value.email.trim();
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
    throw new Error("Enter a valid email address.");
  }

  if (registerForm.value.password.length < 6) {
    throw new Error("Password must contain at least 6 characters.");
  }
}

async function submitAuth() {
  error.value = "";
  loading.value = true;

  try {
    if (isLogin.value) {
      await auth.login(loginForm.value);
    } else {
      validateRegisterForm();

      if (registerForm.value.password !== registerForm.value.confirmPassword) {
        throw new Error("Passwords do not match.");
      }

      await auth.register({
        username: registerForm.value.username,
        nickname: registerForm.value.nickname,
        email: registerForm.value.email,
        password: registerForm.value.password,
      });
    }

    await router.push("/chat");
  } catch (e) {
    error.value = e instanceof Error ? e.message : "Authentication error.";
  } finally {
    loading.value = false;
  }
}
</script>

<template>
  <div class="auth-page">
    <section class="auth-card">
      <aside class="hero">
        <div class="badge">Telegram Style</div>
        <h1>Secure messenger with realtime chat and account settings</h1>
        <p>
          Full stack app with private JWT auth cookie, direct and group chats, profile,
          custom themes, privacy and notifications.
        </p>
      </aside>

      <article class="form-card">
        <div class="tabs">
          <router-link to="/login" class="tab" :class="{ active: isLogin }">Sign in</router-link>
          <router-link to="/register" class="tab" :class="{ active: !isLogin }">Register</router-link>
        </div>

        <form class="form" @submit.prevent="submitAuth">
          <template v-if="isLogin">
            <label>
              <span>Username or email</span>
              <input v-model.trim="loginForm.login" required minlength="3" />
            </label>

            <label>
              <span>Password</span>
              <input v-model="loginForm.password" type="password" required minlength="6" />
            </label>
          </template>

          <template v-else>
            <label>
              <span>Username</span>
              <input v-model.trim="registerForm.username" required minlength="3" maxlength="32" />
            </label>
            <label>
              <span>Nickname</span>
              <input v-model.trim="registerForm.nickname" required minlength="2" maxlength="40" />
            </label>
            <label>
              <span>Email</span>
              <input v-model.trim="registerForm.email" type="email" required />
            </label>
            <label>
              <span>Password</span>
              <input v-model="registerForm.password" type="password" required minlength="6" />
            </label>
            <label>
              <span>Confirm password</span>
              <input v-model="registerForm.confirmPassword" type="password" required minlength="6" />
            </label>
          </template>

          <p v-if="error" class="error">{{ error }}</p>

          <button class="submit-btn" :disabled="loading" type="submit">
            {{ loading ? "Please wait..." : isLogin ? "Open chat" : "Create account" }}
          </button>
        </form>
      </article>
    </section>
  </div>
</template>

<style scoped>
.auth-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  padding: 1rem;
}

.auth-card {
  width: min(1100px, 100%);
  border: 1px solid var(--line-color);
  border-radius: calc(var(--radius) + 12px);
  background: var(--surface-color);
  box-shadow: 0 26px 80px rgba(12, 20, 40, 0.2);
  display: grid;
  grid-template-columns: 1fr 1fr;
  overflow: hidden;
}

.hero {
  padding: clamp(1.2rem, 2vw, 2.2rem);
  background:
    linear-gradient(160deg, color-mix(in srgb, var(--primary-color) 18%, transparent) 0%, transparent 70%),
    linear-gradient(120deg, color-mix(in srgb, var(--accent-color) 12%, transparent) 0%, transparent 78%),
    var(--surface-2);
}

.badge {
  display: inline-flex;
  padding: 0.35rem 0.7rem;
  border-radius: 999px;
  color: #fff;
  background: var(--primary-color);
  font-size: 0.8rem;
  font-weight: 700;
}

.hero h1 {
  margin: 1rem 0 0;
  line-height: 1.1;
  font-size: clamp(1.5rem, 2.2vw, 2.3rem);
}

.hero p {
  margin-top: 0.8rem;
  color: var(--muted-color);
  max-width: 42ch;
}

.form-card {
  padding: clamp(1rem, 2vw, 2rem);
}

.tabs {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 0.25rem;
  border-radius: var(--radius);
  padding: 0.2rem;
  background: var(--surface-2);
}

.tab {
  text-align: center;
  text-decoration: none;
  border-radius: calc(var(--radius) - 4px);
  color: var(--muted-color);
  padding: 0.7rem;
  font-weight: 700;
}

.tab.active {
  color: var(--text-color);
  background: var(--surface-color);
  box-shadow: 0 10px 20px rgba(13, 24, 46, 0.1);
}

.form {
  margin-top: 1rem;
  display: grid;
  gap: 0.8rem;
}

label {
  display: grid;
  gap: 0.35rem;
}

label span {
  font-size: 0.84rem;
  color: var(--muted-color);
}

input {
  border: 1px solid var(--line-color);
  border-radius: calc(var(--radius) - 2px);
  background: var(--surface-color);
  color: var(--text-color);
  padding: 0.7rem 0.75rem;
}

input:focus {
  outline: none;
  border-color: var(--primary-color);
  box-shadow: 0 0 0 4px color-mix(in srgb, var(--primary-color) 22%, transparent);
}

.submit-btn {
  margin-top: 0.2rem;
  border: 0;
  border-radius: var(--radius);
  background: linear-gradient(135deg, var(--primary-color) 0%, var(--accent-color) 100%);
  color: #fff;
  font-weight: 700;
  padding: 0.85rem 1rem;
  cursor: pointer;
}

.submit-btn:disabled {
  opacity: 0.72;
  cursor: not-allowed;
}

.error {
  margin: 0;
  color: var(--danger-color);
  font-size: 0.88rem;
}

@media (max-width: 920px) {
  .auth-card {
    grid-template-columns: 1fr;
  }
}
</style>
