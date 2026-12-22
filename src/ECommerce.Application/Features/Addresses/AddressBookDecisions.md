# Address book decision

Addresses are private user-owned records exposed through authenticated CRUD endpoints at `/api/addresses`. The owner is always read from the JWT `sub`; request bodies and route parameters never accept a user ID. Reads, updates, and deletes query by both address ID and owner ID, so a foreign address is reported as not found. The address captures recipient, contact phone, two address lines, city, optional state/province, postal code, and a two-letter uppercase country code. Addresses are not marked as defaults in this task; checkout can choose an explicit address later.
