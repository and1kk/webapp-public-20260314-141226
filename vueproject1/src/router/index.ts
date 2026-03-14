import { createRouter, createWebHistory } from "vue-router";
import { useAuthStore } from "../store/authStore";
import AuthView from "../views/AuthView.vue";
import ChatView from "../views/ChatView.vue";
import SettingsView from "../views/SettingsView.vue";

const routes = [
  {
    path: "/",
    redirect: "/chat",
  },
  {
    path: "/login",
    name: "login",
    component: AuthView,
    props: { mode: "login" },
    meta: { guestOnly: true },
  },
  {
    path: "/register",
    name: "register",
    component: AuthView,
    props: { mode: "register" },
    meta: { guestOnly: true },
  },
  {
    path: "/chat",
    name: "chat",
    component: ChatView,
    meta: { requiresAuth: true },
  },
  {
    path: "/settings",
    name: "settings",
    component: SettingsView,
    meta: { requiresAuth: true },
  },
];

export const router = createRouter({
  history: createWebHistory(),
  routes,
});

router.beforeEach(async (to) => {
  const auth = useAuthStore();

  if (!auth.isInitialized.value) {
    await auth.fetchMe();
  }

  if (to.meta.requiresAuth && !auth.isAuthenticated.value) {
    return { name: "login" };
  }

  if (to.meta.guestOnly && auth.isAuthenticated.value) {
    return { name: "chat" };
  }

  return true;
});
