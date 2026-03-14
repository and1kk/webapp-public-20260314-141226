<script lang="ts" setup>
import { ref } from "vue";

interface LoginForm {
  email: string;
  password: string;
}

const loginForm = ref<LoginForm>({
  email: "",
  password: "",
});

const errorMessage = ref<string>("");
const successMessage = ref<string>("");

const profile = ref<Record<string, unknown> | null>(null);

const getProfile = async (token: string) => {
  await fetch("/api/v1/profile", {
    method: "GET",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${token}`,
    },
  })
    .then((res) => res.json())
    .then((data) => {
      console.log(data);
      profile.value = data;
    })
    .catch((err) => {
      console.error(err);
    });
};

const clickLogin = async () => {
  await fetch("/api/v1/auth/login", {
    method: "POST",
    headers: {
      "Content-Type": "application/json",
    },
    body: JSON.stringify(loginForm.value),
  })
    .then((res) => res.json())
    .then(async (data) => {
      console.log(data);
      if (data.success) {
        successMessage.value = "Login successful";
        await getProfile(data.token);
      } else {
        errorMessage.value = data.error || "Login failed";
      }

      setTimeout(() => {
        successMessage.value = "";
        errorMessage.value = "";
      }, 3000);
    })
    .catch((err) => {
      console.error(err);
      errorMessage.value = "Login failed";
      setTimeout(() => {
        errorMessage.value = "";
      }, 3000);
    });
};
</script>

<template>
  <section class="login-card">
    <h2 class="title">Login</h2>

    <div v-if="profile" class="profile-preview">
      <div class="profile-title">Profile data</div>
      <pre>{{ JSON.stringify(profile, null, 2) }}</pre>
    </div>

    <div class="form-wrap">
      <div class="form-group">
        <label for="email">Email:</label>
        <input type="email" id="email" name="email" v-model="loginForm.email" required />
      </div>

      <div class="form-group">
        <label for="password">Password:</label>
        <input
          type="password"
          id="password"
          name="password"
          v-model="loginForm.password"
          required
        />
      </div>

      <div v-if="errorMessage.length > 0" class="error-message">{{ errorMessage }}</div>
      <div v-if="successMessage.length > 0" class="success-message">{{ successMessage }}</div>

      <button type="button" class="login-btn" @click="clickLogin">Login</button>
    </div>
  </section>
</template>

<style scoped>
.login-card {
  width: min(100%, 420px);
  margin: 1.5rem auto;
  padding: 1.25rem;
  border-radius: 12px;
  border: 1px solid #e6e9ef;
  background: #fff;
  box-shadow: 0 10px 30px rgba(15, 23, 42, 0.08);
}

.title {
  margin: 0 0 1rem;
  font-size: 1.25rem;
  font-weight: 700;
}

.form-wrap {
  display: flex;
  flex-direction: column;
  gap: 0.9rem;
}

.form-group {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
}

.form-group label {
  font-size: 0.9rem;
  color: #4b5563;
}

.form-group input {
  border: 1px solid #d1d5db;
  border-radius: 10px;
  padding: 0.6rem 0.75rem;
  font-size: 0.95rem;
  outline: none;
  transition:
    border-color 0.2s,
    box-shadow 0.2s;
}

.form-group input:focus {
  border-color: #42b883;
  box-shadow: 0 0 0 3px rgba(66, 184, 131, 0.18);
}

.login-btn {
  margin-top: 0.35rem;
  border: none;
  border-radius: 10px;
  padding: 0.65rem 0.85rem;
  font-size: 0.95rem;
  font-weight: 600;
  color: #fff;
  background: #42b883;
  cursor: pointer;
  transition:
    background-color 0.2s,
    transform 0.1s;
}

.login-btn:hover {
  background: #369d70;
}

.login-btn:active {
  transform: translateY(1px);
}

.error-message {
  color: #dc2626;
  font-size: 0.9rem;
}

.success-message {
  color: #16a34a;
  font-size: 0.9rem;
}

.profile-preview {
  margin-bottom: 1rem;
  padding: 0.75rem;
  background: #f8fafc;
  border-radius: 10px;
  border: 1px solid #e5e7eb;
}

.profile-title {
  margin-bottom: 0.4rem;
  color: #475569;
  font-size: 0.82rem;
  font-weight: 600;
  text-transform: uppercase;
  letter-spacing: 0.02em;
}

.profile-preview pre {
  margin: 0;
  white-space: pre-wrap;
  word-break: break-word;
  font-size: 0.8rem;
  color: #0f172a;
}
</style>
