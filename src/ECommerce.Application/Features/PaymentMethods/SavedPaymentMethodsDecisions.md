# Saved payment methods decision

Saved methods store only a provider name, an opaque tokenized provider method reference, card brand, last four digits, expiry month/year, owner, and creation time. The API never accepts or stores a full PAN or CVV. The payment provider must issue the reference through its tokenization flow; no gateway exists in this project yet, so this task does not verify provider ownership or process charges. Methods are private to the authenticated user and can be listed, added, and removed. Expired methods are rejected. No default method is selected in this task.
