import os
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
D = os.path.join(ROOT, "client", "assets", "ui", "svg", "icons")
M, PL, G, U, PR, PD, I, O, SG = "#8E2F3A", "#F7F1E3", "#B08D3C", "#7A5434", "#2F4F6F", "#E2D5B8", "#2B2420", "#C3913A", "#4F8A7B"
ICONS = {
"menu_continue": f'<path d="M6.5 3.5H17.5V20.5L12 16L6.5 20.5Z" fill="{M}"/><path d="M10 7.5H14" stroke="{PL}" stroke-width="1"/>',
"menu_new_game": f'<path d="M4 9H14.5V20.5H5.5A1.5 1.5 0 0 1 4 19Z" fill="{M}"/><path d="M7 9V20.5" stroke-width="1"/><path d="M20.5 2.5C16 3 12.5 7 11.5 13.5C16.5 12.5 19.5 8.5 20.5 2.5Z" fill="{PL}"/><path d="M11.5 13.5L9.5 17" /><path d="M17 6.5L13.5 11" stroke-width="1"/>',
"menu_load": f'<rect x="3.5" y="6" width="4.5" height="14.5" rx="1" fill="{M}"/><rect x="9" y="3.5" width="5" height="17" rx="1" fill="{PR}"/><path d="M15.5 7L19.8 5.8L22 18.8L17.5 20Z" fill="{U}"/><path d="M3.5 10H8M3.5 16H8M9 8H14M9 15.5H14" stroke="{PL}" stroke-width="1"/>',
"menu_multiplayer": f'<path d="M2.5 4.5H21.5" stroke-width="2"/><path d="M7 4.5V8M16.5 4.5V8" stroke-width="1"/><rect x="3" y="8" width="8.5" height="9" rx="1" fill="{M}"/><circle cx="16.5" cy="13" r="4.5" fill="{PR}"/><path d="M5.5 11.5H9M5.5 14H9" stroke="{PL}" stroke-width="1"/><path d="M14.3 13H18.7" stroke="{PL}" stroke-width="1"/><path d="M4 19.5H10.5M13 19.5H20" stroke-width="1"/>',
"menu_compendium": f'<path d="M12 6C9.5 4.2 6.5 3.8 3 4.5V19C6.5 18.3 9.5 18.7 12 20.5Z" fill="{PL}"/><path d="M12 6C14.5 4.2 17.5 3.8 21 4.5V19C17.5 18.3 14.5 18.7 12 20.5Z" fill="{PD}"/><path d="M5.5 8C7 7.7 8.5 7.8 10 8.5M5.5 11C7 10.7 8.5 10.8 10 11.5M14 8.5C15.5 7.8 17 7.7 18.5 8M14 11.5C15.5 10.8 17 10.7 18.5 11" stroke-width="1"/><path d="M12 6V20.5"/>',
"menu_settings": f'<path d="M18.20 12.00L21.00 12.00" stroke-width="3"/><path d="M16.38 16.38L18.36 18.36" stroke-width="3"/><path d="M12.00 18.20L12.00 21.00" stroke-width="3"/><path d="M7.62 16.38L5.64 18.36" stroke-width="3"/><path d="M5.80 12.00L3.00 12.00" stroke-width="3"/><path d="M7.62 7.62L5.64 5.64" stroke-width="3"/><path d="M12.00 5.80L12.00 3.00" stroke-width="3"/><path d="M16.38 7.62L18.36 5.64" stroke-width="3"/><circle cx="12" cy="12" r="6.6" fill="{PL}"/><path d="M8.2 10.2H15.8M12 8.6V15M9.6 15H14.4" stroke-width="1.3"/><path d="M8.2 10.2L7.2 12.8H9.2ZM15.8 10.2L14.8 12.8H16.8Z" fill="{G}" stroke-width="1"/>',
"menu_quit": f'<rect x="4.5" y="3.5" width="12" height="17" fill="{PD}"/><path d="M4.5 3.5L13 5.5V21.5L4.5 20.5Z" fill="{U}"/><circle cx="11" cy="13.5" r="1" fill="{G}" stroke-width="0.8"/><path d="M7 8.5H10.5M7 16.5H10.5" stroke-width="1" stroke="{PL}"/><path d="M15.5 12H21.5M19 9.5L21.5 12L19 14.5" stroke-width="1.6"/>',
}
if __name__ == "__main__":
    for k, v in ICONS.items():
        s = (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" width="24" height="24">\n'
             f'<g fill="none" stroke="{I}" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">\n{v}\n</g>\n</svg>\n')
        open(os.path.join(D, k + ".svg"), "w").write(s)
