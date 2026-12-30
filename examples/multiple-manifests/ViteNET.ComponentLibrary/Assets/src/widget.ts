/**
 * Name: widget.ts
 * Description: Entry point for the component library greeting widget.
 */

import './widget.css';

const greetings = [
    'Hello from ViteNET.ComponentLibrary!',
    'Served from _content/ViteNET.ComponentLibrary.',
    'Always read from its own Vite manifest.',
    'Works even while the host app uses Vite HMR.',
];

document.querySelectorAll<HTMLElement>('[data-component-widget]').forEach((widget) => {
    const message = widget.querySelector<HTMLElement>('[data-component-greeting]');
    const button = widget.querySelector<HTMLButtonElement>('[data-component-next]');
    if (!message || !button) {
        return;
    }

    let index = 0;
    const render = () => {
        message.textContent = greetings[index];
    };

    button.addEventListener('click', () => {
        index = (index + 1) % greetings.length;
        render();
    });

    render();
});
