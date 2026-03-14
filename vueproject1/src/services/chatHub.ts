import * as signalR from "@microsoft/signalr";
import type { ChannelListItem, ChatListItem, MessageItem, PresencePayload, TypingPayload } from "../types";

interface HubHandlers {
  onMessageReceived: (message: MessageItem) => void;
  onMessageEdited: (message: MessageItem) => void;
  onMessageDeleted: (message: MessageItem) => void;
  onChatUpdated: (chat: ChatListItem) => void;
  onChatCreated: (chat: ChatListItem) => void;
  onChatRemoved: (payload: { id: string; entityType?: "chat" | "channel" }) => void;
  onChannelUpdated: (channel: ChannelListItem) => void;
  onChannelCreated: (channel: ChannelListItem) => void;
  onChannelDeleted: (channelId: string) => void;
  onChannelRemoved: (channelId: string) => void;
  onOnlineUsersChanged: (userIds: string[]) => void;
  onPresenceUpdated: (payload: PresencePayload) => void;
  onTyping: (payload: TypingPayload) => void;
}

export class ChatHubService {
  private connection: signalR.HubConnection | null = null;

  constructor(private readonly handlers: Partial<HubHandlers> = {}) {}

  private bindHandler<K extends keyof HubHandlers>(eventName: string, handler: HubHandlers[K] | undefined) {
    if (!this.connection || !handler) {
      return;
    }

    this.connection.on(eventName, handler as (...args: unknown[]) => void);
  }

  async start() {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      return;
    }

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl("/hubs/chat", {
        withCredentials: true,
      })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    this.bindHandler("MessageReceived", this.handlers.onMessageReceived);
    this.bindHandler("MessageEdited", this.handlers.onMessageEdited);
    this.bindHandler("MessageDeleted", this.handlers.onMessageDeleted);
    this.bindHandler("ChatUpdated", this.handlers.onChatUpdated);
    this.bindHandler("ChatCreated", this.handlers.onChatCreated);
    this.bindHandler("ChatRemoved", this.handlers.onChatRemoved);
    this.bindHandler("ChannelUpdated", this.handlers.onChannelUpdated);
    this.bindHandler("ChannelCreated", this.handlers.onChannelCreated);
    this.bindHandler("ChannelDeleted", this.handlers.onChannelDeleted);
    this.bindHandler("ChannelRemoved", this.handlers.onChannelRemoved);
    this.bindHandler("OnlineUsersChanged", this.handlers.onOnlineUsersChanged);
    this.bindHandler("PresenceUpdated", this.handlers.onPresenceUpdated);
    this.bindHandler("Typing", this.handlers.onTyping);

    await this.connection.start();
  }

  async stop() {
    if (!this.connection) {
      return;
    }

    await this.connection.stop();
    this.connection = null;
  }

  async joinChat(chatId: string) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      return;
    }

    await this.connection.invoke("JoinChat", chatId);
  }

  async leaveChat(chatId: string) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      return;
    }

    await this.connection.invoke("LeaveChat", chatId);
  }

  async joinChannel(channelId: string) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      return;
    }

    await this.connection.invoke("JoinChannel", channelId);
  }

  async leaveChannel(channelId: string) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      return;
    }

    await this.connection.invoke("LeaveChannel", channelId);
  }

  async typing(chatId: string, isTyping: boolean) {
    if (!this.connection || this.connection.state !== signalR.HubConnectionState.Connected) {
      return;
    }

    await this.connection.invoke("Typing", chatId, isTyping);
  }
}
