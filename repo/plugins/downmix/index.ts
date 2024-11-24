import { definePluginSettings } from "@api/Settings";
import { Devs } from "@utils/constants";
import definePlugin, { OptionType } from "@utils/types";

import Plugin from "../betterMicrophone.desktop/index";
import { addSettingsPanelButton, removeSettingsPanelButton, StereoIcon } from "../philsPluginLibrary";

const settings = definePluginSettings({
    downmix: {
        type: OptionType.BOOLEAN,
        description: "Default",
        default: false
    }
});

export let valueDownmix = "0";

function downmix() {
    switch (valueDownmix) {
        case "0":
            valueDownmix = "1";
            break;
        case "1":
            valueDownmix = "0";
            break;
    }

    update();
}

function update() {
    const { microphonePatcher } = Plugin;

    if (microphonePatcher)
        microphonePatcher.forceUpdateTransportationOptions();
}

export default definePlugin({
    name: "Downmix",
    description: "Forces discord to downmix voice audio to mono.",
    dependencies: ["BetterMicrophone"],
    authors: [Devs.desu],

    settings,
    start() {
        valueDownmix = settings.store.downmix ? "0" : "1";
        addSettingsPanelButton({ name: "downmix", icon: StereoIcon, tooltipText: "Mono Output", onClick: downmix });
        update();
    },
    stop() {
        removeSettingsPanelButton("downmix");
        update();
    },
});
