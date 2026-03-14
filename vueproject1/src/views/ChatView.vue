<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from "vue";
import { useRouter } from "vue-router";
import { ChatHubService } from "../services/chatHub";
import { apiRequest } from "../services/http";
import { useAuthStore } from "../store/authStore";
import type { ChannelDetails, ChannelListItem, ChatListItem, MessageItem, SearchResponse, UserSummary } from "../types";
import { formatChatTime } from "../utils/time";

type EntityType = "chat" | "channel";

const router = useRouter();
const auth = useAuthStore();

const chats = ref<ChatListItem[]>([]);
const messages = ref<MessageItem[]>([]);
const activeId = ref<string | null>(null);
const activeType = ref<EntityType | null>(null);

const searchQuery = ref("");
const searchResults = ref<SearchResponse | null>(null);
const draft = ref("");
const error = ref("");
const loading = ref(false);
const listEl = ref<HTMLElement | null>(null);

const showGroupModal = ref(false);
const groupTitle = ref("");
const groupSearch = ref("");
const groupUsers = ref<UserSummary[]>([]);
const groupParticipants = ref<string[]>([]);

const showChannelModal = ref(false);
const channelForm = ref({ name: "", description: "", avatar: "", isPrivate: false, username: "" });
const joinInviteCode = ref("");

const currentUser = computed(() => auth.user.value);
const activeChat = computed(() => {
  if (!activeId.value || !activeType.value) return null;
  return chats.value.find((x) => x.id === activeId.value && getEntityType(x) === activeType.value) ?? null;
});
const canJoinActiveChannel = computed(() => !!activeChat.value && getEntityType(activeChat.value) === "channel" && !activeChat.value.myRole);
const canSend = computed(() => {
  if (!activeChat.value || !draft.value.trim()) return false;
  return getEntityType(activeChat.value) === "channel" ? !!activeChat.value.canPost : true;
});

const hub = new ChatHubService({
  onMessageReceived: (m) => {
    const id = m.scope === "channel" ? m.channelId : m.chatId;
    const type: EntityType = m.scope === "channel" ? "channel" : "chat";
    if (id === activeId.value && type === activeType.value && !messages.value.some((x) => x.id === m.id)) {
      messages.value.push(m);
      scrollBottom();
    }
    patchByMessage(m);
  },
  onMessageEdited: (m) => {
    const i = messages.value.findIndex((x) => x.id === m.id);
    if (i >= 0) messages.value[i] = m;
    patchByMessage(m);
  },
  onMessageDeleted: (m) => {
    const i = messages.value.findIndex((x) => x.id === m.id);
    if (i >= 0) messages.value[i] = m;
    patchByMessage(m);
  },
  onChatUpdated: upsert,
  onChatCreated: upsert,
  onChatRemoved: (p) => removeEntity(p.id, p.entityType === "channel" ? "channel" : undefined),
  onChannelUpdated: (c) => upsert(channelToChat(c)),
  onChannelCreated: (c) => upsert(channelToChat(c)),
  onChannelDeleted: (id) => removeEntity(id, "channel"),
  onChannelRemoved: (id) => removeEntity(id, "channel"),
});

function getEntityType(chat: ChatListItem): EntityType {
  return chat.entityType === "channel" || chat.isChannel ? "channel" : "chat";
}

function channelToChat(channel: ChannelListItem | ChannelDetails): ChatListItem {
  return {
    id: channel.id,
    entityType: "channel",
    isChannel: true,
    title: channel.name,
    isGroup: true,
    avatar: channel.avatar,
    isPrivate: channel.isPrivate,
    username: channel.username,
    subscriberCount: channel.subscriberCount,
    myRole: channel.myRole,
    canPost: channel.canPost,
    lastMessage: channel.lastMessage,
    lastMessageAt: channel.lastMessageAt,
    lastMessageSenderNickname: channel.lastMessageAuthorName,
    unreadCount: 0,
    adminIds: [],
    participants: [],
  };
}

function upsert(chat: ChatListItem) {
  const t = getEntityType(chat);
  const i = chats.value.findIndex((x) => x.id === chat.id && getEntityType(x) === t);
  if (i < 0) chats.value.unshift(chat);
  else chats.value[i] = { ...chats.value[i], ...chat };
  chats.value.sort((a, b) => new Date(b.lastMessageAt ?? 0).getTime() - new Date(a.lastMessageAt ?? 0).getTime());
}

function removeEntity(id: string, type?: EntityType) {
  chats.value = chats.value.filter((x) => x.id !== id || (type && getEntityType(x) !== type));
  if (activeId.value === id && (!type || activeType.value === type)) {
    activeId.value = null;
    activeType.value = null;
    messages.value = [];
  }
}

function patchByMessage(m: MessageItem) {
  const id = m.scope === "channel" ? m.channelId : m.chatId;
  const type: EntityType = m.scope === "channel" ? "channel" : "chat";
  if (!id) return;

  const i = chats.value.findIndex((x) => x.id === id && getEntityType(x) === type);
  if (i < 0) return;

  const chat = chats.value[i];
  if (!chat) return;
  chats.value[i] = {
    ...chat,
    lastMessage: m.text,
    lastMessageAt: m.createdAt,
    lastMessageSenderNickname: m.sender.nickname,
  };
  chats.value.sort((a, b) => new Date(b.lastMessageAt ?? 0).getTime() - new Date(a.lastMessageAt ?? 0).getTime());
}

function initials(name: string) {
  const p = name.trim().split(" ").filter(Boolean);
  return `${p[0]?.[0] ?? ""}${p[1]?.[0] ?? ""}`.toUpperCase() || "U";
}

function scrollBottom() {
  nextTick(() => {
    if (listEl.value) listEl.value.scrollTop = listEl.value.scrollHeight;
  });
}

async function loadAll() {
  const [chatItems, channelItems] = await Promise.all([
    apiRequest<ChatListItem[]>("/api/chats"),
    apiRequest<ChannelListItem[]>("/api/channels"),
  ]);

  const map = new Map<string, ChatListItem>();
  for (const c of chatItems) map.set(`${getEntityType(c)}:${c.id}`, c);
  for (const ch of channelItems) map.set(`channel:${ch.id}`, channelToChat(ch));
  chats.value = Array.from(map.values()).sort((a, b) => new Date(b.lastMessageAt ?? 0).getTime() - new Date(a.lastMessageAt ?? 0).getTime());
}

async function openEntity(item: ChatListItem) {
  const type = getEntityType(item);
  if (activeId.value === item.id && activeType.value === type) return;

  if (activeId.value && activeType.value === "chat") await hub.leaveChat(activeId.value);
  if (activeId.value && activeType.value === "channel") await hub.leaveChannel(activeId.value);

  activeId.value = item.id;
  activeType.value = type;

  const path = type === "channel" ? `/api/channels/${item.id}/messages` : `/api/chats/${item.id}/messages`;
  messages.value = await apiRequest<MessageItem[]>(path);

  if (type === "chat") await hub.joinChat(item.id);
  else await hub.joinChannel(item.id);

  scrollBottom();
}

async function sendMessage() {
  if (!activeChat.value || !canSend.value) return;
  const type = getEntityType(activeChat.value);
  const path = type === "channel" ? `/api/channels/${activeChat.value.id}/messages` : `/api/chats/${activeChat.value.id}/messages`;
  const sent = await apiRequest<MessageItem>(path, { method: "POST", body: JSON.stringify({ text: draft.value, attachments: [] }) });
  draft.value = "";
  if (!messages.value.some((m) => m.id === sent.id)) messages.value.push(sent);
  patchByMessage(sent);
  scrollBottom();
}

async function editMessage(m: MessageItem) {
  if (m.sender.id !== currentUser.value?.id) return;
  const text = window.prompt("Edit message", m.text)?.trim();
  if (!text) return;
  const edited = await apiRequest<MessageItem>(`/api/messages/${m.id}`, { method: "PATCH", body: JSON.stringify({ text }) });
  const i = messages.value.findIndex((x) => x.id === edited.id);
  if (i >= 0) messages.value[i] = edited;
  patchByMessage(edited);
}

async function runSearch(v: string) {
  const term = v.trim();
  if (!term) {
    searchResults.value = null;
    return;
  }
  searchResults.value = await apiRequest<SearchResponse>(`/api/search?query=${encodeURIComponent(term)}`);
}

async function createDirect(userId: string) {
  const chat = await apiRequest<ChatListItem>(`/api/chats/direct/${userId}`, { method: "POST" });
  upsert(chat);
  await openEntity(chat);
  searchQuery.value = "";
  searchResults.value = null;
}

async function openOrJoinChannel(channel: ChannelListItem) {
  if (!channel.isJoined) {
    const details = await apiRequest<ChannelDetails>(`/api/channels/${channel.id}/join`, { method: "POST", body: JSON.stringify({ inviteCode: "" }) });
    upsert(channelToChat(details));
  } else {
    upsert(channelToChat(channel));
  }

  const item = chats.value.find((x) => x.id === channel.id && getEntityType(x) === "channel");
  if (item) await openEntity(item);

  searchQuery.value = "";
  searchResults.value = null;
}

async function createGroup() {
  if (!groupTitle.value.trim() || groupParticipants.value.length < 2) return;
  const chat = await apiRequest<ChatListItem>("/api/chats/group", {
    method: "POST",
    body: JSON.stringify({ title: groupTitle.value, participantIds: groupParticipants.value }),
  });
  upsert(chat);
  showGroupModal.value = false;
  groupTitle.value = "";
  groupSearch.value = "";
  groupUsers.value = [];
  groupParticipants.value = [];
  await openEntity(chat);
}

function toggleGroupUser(id: string) {
  groupParticipants.value = groupParticipants.value.includes(id)
    ? groupParticipants.value.filter((x) => x !== id)
    : [...groupParticipants.value, id];
}

async function createChannel() {
  if (!channelForm.value.name.trim()) return;
  const details = await apiRequest<ChannelDetails>("/api/channels", {
    method: "POST",
    body: JSON.stringify({
      name: channelForm.value.name,
      description: channelForm.value.description,
      avatar: channelForm.value.avatar,
      isPrivate: channelForm.value.isPrivate,
      username: channelForm.value.isPrivate ? "" : channelForm.value.username,
    }),
  });
  upsert(channelToChat(details));
  showChannelModal.value = false;
  channelForm.value = { name: "", description: "", avatar: "", isPrivate: false, username: "" };

  const item = chats.value.find((x) => x.id === details.id && getEntityType(x) === "channel");
  if (item) await openEntity(item);
}

async function joinActiveChannel() {
  if (!activeChat.value || getEntityType(activeChat.value) !== "channel") return;
  const details = await apiRequest<ChannelDetails>(`/api/channels/${activeChat.value.id}/join`, {
    method: "POST",
    body: JSON.stringify({ inviteCode: joinInviteCode.value.trim() }),
  });
  upsert(channelToChat(details));
  joinInviteCode.value = "";
}

async function logout() {
  await hub.stop();
  await auth.logout();
  await router.push("/login");
}

watch(searchQuery, (v) => void runSearch(v));
watch(groupSearch, async (v) => {
  groupUsers.value = v.trim() ? await apiRequest<UserSummary[]>(`/api/users?query=${encodeURIComponent(v)}`) : [];
});

onMounted(async () => {
  try {
    loading.value = true;
    if (!auth.isInitialized.value) await auth.fetchMe();
    if (!auth.user.value) {
      await router.push("/login");
      return;
    }

    await hub.start();
    await loadAll();
    if (chats.value[0]) await openEntity(chats.value[0]);
  } catch (e) {
    error.value = e instanceof Error ? e.message : "Failed to load";
  } finally {
    loading.value = false;
  }
});

onBeforeUnmount(async () => {
  await hub.stop();
});
</script>

<template>
  <div class="layout">
    <aside class="sidebar">
      <header class="top">
        <div>
          <strong>{{ currentUser?.nickname }}</strong>
          <p>@{{ currentUser?.username }}</p>
        </div>
        <div class="actions">
          <button @click="router.push('/settings')">Settings</button>
          <button @click="logout">Logout</button>
        </div>
      </header>

      <div class="search"><input v-model.trim="searchQuery" placeholder="Search users, chats, channels" /></div>

      <section v-if="searchResults" class="results">
        <button v-for="c in searchResults.chats" :key="`sc-${c.id}`" @click="openEntity(c)">{{ c.title }}</button>
        <button v-for="u in searchResults.users" :key="`su-${u.id}`" @click="createDirect(u.id)">{{ u.nickname }}</button>
        <button v-for="ch in searchResults.channels" :key="`sh-${ch.id}`" @click="openOrJoinChannel(ch)">
          {{ ch.name }} · {{ ch.isJoined ? "open" : ch.isPrivate ? "private" : "join" }}
        </button>
      </section>

      <div class="tools">
        <button @click="showGroupModal = true">New group</button>
        <button @click="showChannelModal = true">New channel</button>
      </div>

      <section class="chat-list">
        <button v-for="chat in chats" :key="`${chat.entityType}-${chat.id}`" class="chat-item" :class="{ active: chat.id === activeId && chat.entityType === activeType }" @click="openEntity(chat)">
          <span class="avatar">{{ initials(chat.title) }}</span>
          <span class="meta">
            <strong>{{ chat.title }}</strong>
            <small>{{ chat.lastMessage ?? "No messages" }}</small>
          </span>
          <span class="kind">{{ getEntityType(chat) }}</span>
        </button>
      </section>
    </aside>

    <main class="content">
      <header class="head" v-if="activeChat">
        <div>
          <h2>{{ activeChat.title }}</h2>
          <p>
            {{ getEntityType(activeChat) === "channel" ? `${activeChat.subscriberCount} subscribers` : "chat" }}
          </p>
        </div>
        <time>{{ formatChatTime(activeChat.lastMessageAt) }}</time>
      </header>

      <div v-if="canJoinActiveChannel" class="join-row">
        <input v-if="activeChat?.isPrivate" v-model.trim="joinInviteCode" placeholder="Invite code" />
        <button @click="joinActiveChannel">Join channel</button>
      </div>

      <section ref="listEl" class="messages">
        <article v-for="m in messages" :key="m.id" class="msg" :class="{ mine: m.sender.id === currentUser?.id }">
          <p class="author">{{ m.sender.nickname }}</p>
          <p>{{ m.text }}</p>
          <div class="msg-foot">
            <time>{{ formatChatTime(m.createdAt) }}</time>
            <button v-if="m.sender.id === currentUser?.id" @click="editMessage(m)">Edit</button>
          </div>
        </article>
      </section>

      <footer class="composer" v-if="activeChat">
        <textarea v-model="draft" rows="2" :placeholder="getEntityType(activeChat) === 'channel' && !activeChat.canPost ? 'Only admins can post' : 'Write message...'" @keydown.enter.ctrl.exact.prevent="sendMessage"></textarea>
        <button :disabled="!canSend" @click="sendMessage">{{ getEntityType(activeChat) === "channel" ? "Post" : "Send" }}</button>
      </footer>

      <div v-else class="empty">Select chat</div>
    </main>

    <div v-if="showGroupModal" class="modal-bg" @click.self="showGroupModal = false">
      <div class="modal">
        <h3>Create group</h3>
        <input v-model.trim="groupTitle" placeholder="Group name" />
        <input v-model.trim="groupSearch" placeholder="Search users" />
        <button v-for="u in groupUsers" :key="u.id" :class="{ selected: groupParticipants.includes(u.id) }" @click="toggleGroupUser(u.id)">{{ u.nickname }}</button>
        <button @click="createGroup">Create</button>
      </div>
    </div>

    <div v-if="showChannelModal" class="modal-bg" @click.self="showChannelModal = false">
      <div class="modal">
        <h3>Create channel</h3>
        <input v-model.trim="channelForm.name" placeholder="Name" />
        <textarea v-model.trim="channelForm.description" rows="3" placeholder="Description"></textarea>
        <input v-model.trim="channelForm.avatar" placeholder="Avatar URL" />
        <label><input v-model="channelForm.isPrivate" type="checkbox" /> Private channel</label>
        <input v-if="!channelForm.isPrivate" v-model.trim="channelForm.username" placeholder="Public username" />
        <button @click="createChannel">Create</button>
      </div>
    </div>

    <p v-if="error" class="error">{{ error }}</p>
    <p v-if="loading" class="loading">Loading...</p>
  </div>
</template>

<style scoped>
.layout {
  min-height: 100vh;
  display: grid;
  grid-template-columns: 320px 1fr;
  gap: 0.8rem;
  padding: 0.8rem;
}

.sidebar,
.content {
  border: 1px solid var(--line-color);
  border-radius: 14px;
  background: var(--surface-color);
  overflow: hidden;
}

.sidebar {
  display: grid;
  grid-template-rows: auto auto auto 1fr;
}

.top {
  display: flex;
  justify-content: space-between;
  gap: 0.6rem;
  align-items: center;
  padding: 0.8rem;
  border-bottom: 1px solid var(--line-color);
}

.top p {
  margin: 0.2rem 0 0;
  color: var(--muted-color);
  font-size: 0.8rem;
}

.actions,
.tools {
  display: flex;
  gap: 0.4rem;
}

.search {
  padding: 0.7rem;
}

.search input,
textarea,
.modal input,
.modal textarea,
.join-row input {
  width: 100%;
  border: 1px solid var(--line-color);
  border-radius: 10px;
  padding: 0.6rem 0.7rem;
  background: var(--surface-2);
  color: var(--text-color);
}

.results {
  padding: 0 0.7rem 0.5rem;
  display: grid;
  gap: 0.3rem;
  max-height: 180px;
  overflow: auto;
}

.chat-list {
  padding: 0.5rem;
  overflow: auto;
}

.chat-item {
  width: 100%;
  border: 1px solid transparent;
  border-radius: 10px;
  padding: 0.5rem;
  display: grid;
  grid-template-columns: auto 1fr auto;
  gap: 0.5rem;
  align-items: center;
  text-align: left;
  background: transparent;
  color: var(--text-color);
}

.chat-item:hover {
  background: color-mix(in srgb, var(--surface-2) 75%, transparent);
}

.chat-item.active {
  border-color: color-mix(in srgb, var(--primary-color) 48%, var(--line-color));
  background: color-mix(in srgb, var(--primary-color) 15%, var(--surface-2));
}

.avatar {
  width: 36px;
  height: 36px;
  border-radius: 50%;
  display: grid;
  place-items: center;
  font-weight: 700;
  color: var(--primary-contrast);
  background: linear-gradient(140deg, var(--primary-color), var(--accent-color));
}

.meta {
  min-width: 0;
}

.meta strong,
.meta small {
  display: block;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.meta small {
  color: var(--muted-color);
}

.kind {
  font-size: 0.66rem;
  text-transform: uppercase;
  color: var(--muted-color);
}

.head {
  padding: 0.8rem;
  border-bottom: 1px solid var(--line-color);
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 0.6rem;
}

.head h2 {
  margin: 0;
}

.head p {
  margin: 0.2rem 0 0;
  color: var(--muted-color);
}

.join-row {
  padding: 0.7rem 0.8rem;
  display: flex;
  gap: 0.4rem;
  align-items: center;
  border-bottom: 1px solid var(--line-color);
}

.messages {
  padding: 0.8rem;
  display: grid;
  gap: 0.45rem;
  overflow: auto;
  min-height: 320px;
}

.msg {
  border: 1px solid var(--line-color);
  border-radius: 12px;
  padding: 0.55rem;
  max-width: 75%;
  background: var(--bubble-in);
  color: var(--bubble-in-text);
}

.msg.mine {
  margin-left: auto;
  background: var(--bubble-out);
  color: var(--bubble-out-text);
}

.msg p {
  margin: 0;
}

.author {
  margin-bottom: 0.2rem !important;
  font-size: 0.78rem;
  color: color-mix(in srgb, var(--primary-color) 80%, currentColor);
}

.msg-foot {
  margin-top: 0.3rem;
  display: flex;
  gap: 0.45rem;
  justify-content: flex-end;
  align-items: center;
}

.composer {
  border-top: 1px solid var(--line-color);
  padding: 0.8rem;
  display: grid;
  grid-template-columns: 1fr auto;
  gap: 0.5rem;
}

.empty {
  display: grid;
  place-items: center;
  min-height: 320px;
  color: var(--muted-color);
}

button {
  border: 1px solid var(--line-color);
  border-radius: 10px;
  background: var(--surface-2);
  color: var(--text-color);
  padding: 0.48rem 0.65rem;
  cursor: pointer;
  font-weight: 650;
}

button:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.modal-bg {
  position: fixed;
  inset: 0;
  background: rgba(12, 18, 28, 0.56);
  display: grid;
  place-items: center;
  z-index: 30;
  padding: 1rem;
}

.modal {
  width: min(430px, 100%);
  background: var(--surface-color);
  border: 1px solid var(--line-color);
  border-radius: 14px;
  padding: 0.8rem;
  display: grid;
  gap: 0.45rem;
}

.selected {
  background: color-mix(in srgb, var(--primary-color) 17%, var(--surface-2));
}

.error,
.loading {
  position: fixed;
  right: 1rem;
  bottom: 1rem;
  margin: 0;
  padding: 0.5rem 0.7rem;
  border-radius: 8px;
  z-index: 40;
}

.error {
  color: #fff;
  background: rgba(210, 67, 67, 0.95);
}

.loading {
  bottom: 3.4rem;
  color: #fff;
  background: rgba(0, 0, 0, 0.75);
}

@media (max-width: 900px) {
  .layout {
    grid-template-columns: 1fr;
  }

  .msg {
    max-width: 92%;
  }
}
</style>
