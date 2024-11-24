import { definePluginSettings } from "@api/Settings";
import { GuildChannelStore, Menu, React } from "@webpack/common";
import { NavContextMenuPatchCallback } from "@api/ContextMenu";
import { Devs } from "@utils/constants";
import type { Channel } from "discord-types/general";
import definePlugin, { OptionType } from "@utils/types";
import { debounce } from "@shared/debounce";
import { getCurrentGuild, sendMessage } from "@utils/discord";
import { UserContextProps } from "plugins/biggerStreamPreview";

const presets = [
    // Dadscord
    {
        claim: "!voice-claim",
        clean: "!voice-clean",
        hide: "!voice-hide",
        reveal: "!voice-reveal",
        limit: "!voice-limit ",
        lock: "!voice-lock",
        unlock: "!voice-unlock",

        ban: "!voice-ban ",
        kick: "!voice-kick ",
        unban: "!voice-unban ",
        transfer: "!voice-transfer ",

        channelId: "869509117398630420",
        guildId: "319560327719026709"
    },
]

const settings = definePluginSettings({
    preset: {
        description: "Choose a server",
        type: OptionType.SELECT,
        options: [
            { label: "Dadscord", value: 0, default: true },
        ],
        restartNeeded: false,
    }
});

interface VoiceChannelContextProps {
    channel: Channel;
}

function proxyMsg(message: string) {
    sendMessage(presets[settings.store.preset].channelId, { content: message }, false);
}

const VoiceChannelContext: NavContextMenuPatchCallback = (children, { channel }: VoiceChannelContextProps) => {
    // only for voice and stage channels
    if (!channel || (channel.type !== 2 && channel.type !== 13)) return;

    if (channel.guild_id !== presets[settings.store.preset].guildId) return;

    const guildChannels: { VOCAL: { channel: Channel, comparator: number }[] } = GuildChannelStore.getChannels(channel.guild_id);
    const voiceChannels = guildChannels.VOCAL.map(({ channel }) => channel).filter(({ id }) => id !== channel.id);

    children.splice(
        -1,
        0,
        <Menu.MenuItem
            label="Quick Actions"
            key="qsa"
            id="qsa"
        >

            <Menu.MenuItem
                key="qsa-voice-claim"
                id="qsa-voice-claim"
                label="Claim ownership"
                action={() => proxyMsg(presets[settings.store.preset].claim)}
            />

            <Menu.MenuItem
                key="qsa-voice-clean"
                id="qsa-voice-clean"
                label="Voice clean"
                action={() => proxyMsg(presets[settings.store.preset].clean)}
            />

            <Menu.MenuItem
                key="qsa-voice-hide"
                id="qsa-voice-hide"
                label="Hide channel"
                action={() => proxyMsg(presets[settings.store.preset].hide)}
            />

            <Menu.MenuItem
                key="qsa-voice-reveal"
                id="qsa-voice-reveal"
                label="Reveal channel"
                action={() => proxyMsg(presets[settings.store.preset].reveal)}
            />

            <Menu.MenuControlItem
                id="qsa-voice-limit"
                label="Voice limit"
                control={(props, ref) => (
                    <Menu.MenuSliderControl
                        ref={ref}
                        {...props}
                        minValue={0}
                        maxValue={16}
                        value={channel.userLimit ?? 0}
                        onChange={debounce((value: number) => proxyMsg(presets[settings.store.preset].limit + value.toFixed(0)), 500)}
                        renderValue={(value: number) => `${value.toFixed(0)}`}
                    />
                )}
            />

            <Menu.MenuItem
                key="qsa-lock"
                id="qsa-lock"
                label="Lock channel"
                action={() => proxyMsg(presets[settings.store.preset].lock)}
            />

            <Menu.MenuItem
                key="qsa-unlock"
                id="qsa-unlock"
                label="Unlock channel"
                action={() => proxyMsg(presets[settings.store.preset].unlock)}
            />

        </Menu.MenuItem>
    );
};


export const UserContext: NavContextMenuPatchCallback = (children, { user }: UserContextProps) => {
    if (user && getCurrentGuild()?.id === presets[settings.store.preset].guildId)
    {
        children.push(<Menu.MenuSeparator />, <Menu.MenuItem
            label="Quick Actions"
            key="qsa-user"
            id="qsa-user"
        >
            <Menu.MenuItem
                key="qsa-user-ban"
                id="qsa-user-ban"
                label="Ban user"
                action={() => proxyMsg(presets[settings.store.preset].ban + user.id)}
            />
            <Menu.MenuItem
                key="qsa-user-kick"
                id="qsa-user-kick"
                label="Kick user"
                action={() => proxyMsg(presets[settings.store.preset].kick + user.id)}
            />
            <Menu.MenuItem
                key="qsa-user-unban"
                id="qsa-user-unban"
                label="Unban user"
                action={() => proxyMsg(presets[settings.store.preset].unban + user.id)}
            />
            <Menu.MenuItem
                key="qsa-user-transfer"
                id="qsa-user-transfer"
                label="Transfer ownership"
                action={() => proxyMsg(presets[settings.store.preset].transfer + user.id)}
            />
            </Menu.MenuItem>);
    }
};


export default definePlugin({
    name: "QuickActions",
    description: "Very server-specific actions!",
    authors: [Devs.desu],
    settings,
    contextMenus: {
        "user-context": UserContext,
        "channel-context": VoiceChannelContext
    }
});
