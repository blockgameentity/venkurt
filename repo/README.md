# venkurt
![Discord](https://discord.com/api/guilds/1122183427815395420/widget.png?style=shield)<br>

Third-party plugin pack for Vencord

## How to Install

1. Download the latest build from [here](https://github.com/blockgameentity/venkurt/releases/latest)
2. Run it and be patient! You are essentially downloading and building the entire Vencord repository + all of the plugins included in venkurt and the ones you choose.
3. When it's done, you should be able to choose which installed Discord channel to install venkurt to.
4. Click Install and you're done. By default, the installer will install OpenAsar as well.

## My Plugins

* downmix
* fake deafen

## Other Plugins

* [Syncxv's Gif Collection](https://github.com/Syncxv/vc-gif-collections)
* [Syncxv's MessageLoggerEnhanced](https://github.com/Syncxv/vc-message-logger-enhanced)
* [Syncxv's Timezones](https://github.com/Syncxv/vc-timezones)
* [Phil's BetterMicrophone](https://github.com/philhk/Vencord)
* [Phil's BetterScreenshare](https://github.com/philhk/Vencord)
* [ImSkully's ToastNotifications](https://github.com/Vendicated/Vencord/pull/1806)

## Advanced Section

The Advanced section is currently an experimental way of customizing what plugins you want. Most repositories should work, however as stated, it's still experimental. Multi-line functionality has not been tested yet, since there is rarely any need for that. Sparse functionality has also not been tested much, be careful!

## Unresolved issues

### Cross-platform Support

Linux ~~is being worked on~~ will not get any official executable. I don't want to support Linux because I don't need it nor do any of my friends. Mac is not supported since Vencord does not have a Mac build for the CLI installer.

### Git as a Dependency

Git is a PITA to get working in a Windows environment at times.
While libgit2 does not support sparse checkout, it's still leagues faster than normal git as well as not being a huge PITA!! 