# YMMKeyboard Third-Party Notices

This repository is distributed under the MIT License. See [LICENSE](LICENSE) for the full text.

This file summarizes third-party components that may be included in, linked from,
or used to build the distributed plugin and firmware outputs.

The full license texts for these components are included under `third_party_licenses/`.

## Third-party components

### HidSharp 2.1.0

- Used by: `ymm-plugin/src/YMMKeyboardPlugin`
- License: Apache License 2.0
- Source: https://github.com/IntergatedCircuits/HidSharp
- NOTICE: included in `third_party_licenses/HidSharp-NOTICE.txt`

### System.IO.Ports 10.0.2

- Used by: `ymm-plugin/src/YMMKeyboardPlugin`
- License: MIT License
- Source: https://www.nuget.org/packages/System.IO.Ports

### Raspberry Pi pico-sdk

- Used by: `firmware/src/RP2040TinyUsb`
- License: BSD-3-Clause
- Source: https://github.com/raspberrypi/pico-sdk

### TinyUSB

- Used by: `firmware/src/RP2040TinyUsb`
- License: MIT License
- Source: https://github.com/hathach/tinyusb

## Notes for physical product distribution

YMMKeyboard hardware products may include firmware built using the Raspberry Pi pico-sdk and TinyUSB.

The product sales page, user manual, GitHub repository, and/or release package should provide access to this notice and the full license texts.

## Build-time dependencies

The firmware build may also depend on third-party toolchains and SDK components obtained at build time.
Their licenses are governed by their respective upstream projects.
