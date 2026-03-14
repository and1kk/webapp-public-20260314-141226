export type ThemeMode = "light" | "dark" | "custom";
export type VisibilityMode = "everyone" | "contacts" | "nobody";
export type MessagePermission = "everyone" | "contacts";

export interface AppearanceSettings {
  mode: ThemeMode;
  primaryColor: string;
  accentColor: string;
  backgroundColor: string;
  sidebarColor: string;
  chatBackground: string;
  outgoingBubbleColor: string;
  incomingBubbleColor: string;
  textColor: string;
  mutedTextColor: string;
  fontScale: number;
  radius: number;
}

export interface NotificationSettings {
  soundEnabled: boolean;
  muteChats: boolean;
}

export interface PrivacySettings {
  lastSeenVisibility: VisibilityMode;
  whoCanMessage: MessagePermission;
  profileVisibility: VisibilityMode;
}

export interface UserSummary {
  id: string;
  username: string;
  nickname: string;
  email: string;
  avatar: string;
  bio: string;
  theme: ThemeMode;
  accentColor: string;
  createdAt: string;
  lastSeen: string;
  isOnline: boolean;
}

export interface UserProfile extends UserSummary {
  appearance: AppearanceSettings;
  notifications: NotificationSettings;
  privacy: PrivacySettings;
}

export interface ChatParticipant {
  id: string;
  username: string;
  nickname: string;
  avatar: string;
  isOnline: boolean;
  lastSeen: string;
  isAdmin: boolean;
}

export interface ChatListItem {
  id: string;
  entityType: "chat" | "channel";
  isChannel: boolean;
  title: string;
  isGroup: boolean;
  avatar: string;
  isPrivate: boolean;
  username: string | null;
  subscriberCount: number;
  myRole: string | null;
  canPost: boolean;
  lastMessage: string | null;
  lastMessageAt: string | null;
  lastMessageSenderNickname: string | null;
  unreadCount: number;
  adminIds: string[];
  participants: ChatParticipant[];
}

export interface ChannelListItem {
  id: string;
  name: string;
  description: string;
  avatar: string;
  isPrivate: boolean;
  username: string | null;
  subscriberCount: number;
  isJoined: boolean;
  myRole: string | null;
  canPost: boolean;
  lastMessage: string | null;
  lastMessageAt: string | null;
  lastMessageAuthorName: string | null;
}

export interface ChannelMember {
  userId: string;
  username: string;
  nickname: string;
  avatar: string;
  role: "owner" | "admin" | "subscriber";
  joinedAt: string;
}

export interface ChannelDetails extends ChannelListItem {
  ownerId: string;
  inviteCode: string;
  members: ChannelMember[];
}

export interface AttachmentItem {
  type: "image" | "file" | "link" | string;
  url: string;
  fileName: string;
  mimeType: string;
  size: number;
}

export interface MessageItem {
  id: string;
  scope: "chat" | "channel";
  chatId: string | null;
  channelId: string | null;
  text: string;
  attachments: AttachmentItem[];
  isEdited: boolean;
  editedAt: string | null;
  isDeleted: boolean;
  deletedAt: string | null;
  deletedByAdmin: boolean;
  createdAt: string;
  sender: UserSummary;
}

export interface TypingPayload {
  chatId: string;
  userId: string;
  nickname: string;
  isTyping: boolean;
  at: string;
}

export interface PresencePayload {
  userId: string;
  isOnline: boolean;
  lastSeen: string;
}

export interface SearchResponse {
  users: UserSummary[];
  chats: ChatListItem[];
  channels: ChannelListItem[];
}
