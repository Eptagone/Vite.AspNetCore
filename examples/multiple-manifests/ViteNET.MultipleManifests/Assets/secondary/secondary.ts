/**
 * Name: secondary.ts
 * Description: Entry point for the secondary same-project manifest.
 */

import './secondary.css';

const toggle = document.querySelector<HTMLButtonElement>('#secondary-status-toggle');
const badge = document.querySelector<HTMLElement>('#secondary-status-badge');
const updated = document.querySelector<HTMLElement>('#secondary-status-updated');

if (toggle && badge && updated) {
    let maintenance = false;

    const render = () => {
        badge.textContent = maintenance ? 'Maintenance' : 'Online';
        badge.dataset.state = maintenance ? 'maintenance' : 'online';
        toggle.textContent = maintenance ? 'Switch to Online' : 'Switch to Maintenance';
        updated.textContent = `Last updated: ${new Date().toLocaleTimeString()}`;
    };

    toggle.addEventListener('click', () => {
        maintenance = !maintenance;
        render();
    });
}
