import { Devs } from "@utils/constants";
import definePlugin from "@utils/types";

export default definePlugin({
    name: "ScreenShareCrashFix",
    description: "Fixes Discord's terrible code by not crashing when viewing a stream with an \"unknown\" resolution or FPS.",
    authors: [Devs.desu],
    required: true,
    patches: [
        {
            find: "\"Unknown resolution: \"",
            replacement: {
                match: /throw Error\("Unknown resolution: "\.concat\(([^.]+)\)\)/,
                replace: "return $1;"
            }
        },
        {
            find: "\"Unknown frame rate: \"",
            replacement: {
                match: /throw Error\("Unknown frame rate: "\.concat\(([^])\)\)/,
                replace: "return $1;"
            }
        }
    ],
});
