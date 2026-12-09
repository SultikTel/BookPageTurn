📺 **Full Video Tutorial & Setup Guide:** [Watch on YouTube](https://youtu.be/YxYzs4qjH9E)

# Unity UI Page Flip

A customizable 2D page-flipping system for Unity UI, featuring smooth page-turn animations, realistic page folding, and support for both left-to-right and right-to-left navigation.

## Features

- **2D Page Folding** — Simulates page folding using geometric calculations and UI masking.
- **Smooth Page Animations** — Pages smoothly complete or cancel their flip depending on the release position.
- **Bidirectional Navigation** — Supports flipping pages from left to right and right to left.
- **Dynamic Page Reflection** — The flipping page is reflected across the calculated fold edge.
- **Flexible Page Management** — Organize book content using configurable page spreads.
- **Unity UI Integration** — Built with Unity UI and RectTransform components.
- **Canvas Support** — Supports Screen Space Overlay, Screen Space Camera, and World Space Canvas modes.

## Demo
https://github.com/user-attachments/assets/17e63d6d-16ff-490d-b84c-186c3c9367c9

## Installation

1. Download package and import into your project or clone this repository.
2. Copy the `TelmanBook` folder into your Unity project's `Assets` directory.
3. Make sure the Input System package is installed and enabled.
4. Set up the required UI hierarchy.

### Page Spreads

Each `PageSpread` contains two `RectTransform` references:

- `Left` — Left page of the spread.
- `Right` — Right page of the spread.

Add your page spreads to the `Page Spreads` list in the correct order.

The system uses the current spread index to determine which pages are displayed and which pages are available for flipping.

## How It Works

The folding effect is calculated using 2D geometry:

1. The pointer position determines the desired page-fold position.
2. The position is constrained by the intersection of two circles centered at the book spine.
3. A perpendicular fold edge is calculated between the starting and constrained positions.
4. The intersection mask is positioned and rotated along the fold edge.
5. The opposite page is reflected across the fold edge to simulate the back side of the turning page.
6. Shadow opacity is updated according to the flipping progress.

All page transformations are performed using Unity UI `RectTransform` components.

## Customization

You can customize the flipping behavior through the Inspector:

- **Flip Animation Duration** — Controls how long the automatic page completion or return animation takes.
- **Page Spreads** — Determines the content and order of the book pages.

Additional visual customization can be done through the assigned UI Images, masks, and RectTransforms.

## Limitations

- Designed for 2D page flipping using Unity UI.
- Requires a correctly configured UI hierarchy.
- Page content must be provided through the configured `PageSpread` references.
- The system does not generate page content automatically.

## Credits

This implementation was developed with reference to the mathematical approach used in [UnityBookPageCurl](https://github.com/Dandarawy/UnityBookPageCurl) by Dandarawy.

The original project references the HTML5 page-flipping implementation by [R. Barraza](http://rbarraza.com/html5-canvas-pageflip/).

See the original project for its license and attribution requirements.

## License

See the [LICENSE](LICENSE) file for licensing information.
