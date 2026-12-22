# Ownership authorization decision

Application ownership checks compare the authenticated subject's GUID with the resource owner's GUID. Missing, malformed, or empty user IDs fail closed. Resources are not loaded by this helper; feature handlers must load the resource and pass its persisted owner ID before returning any private data.
