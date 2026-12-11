-- Additive SaaS-only bootstrap resource. No runtime DDL, no changes to Windows/demo migrations.
CREATE TABLE IF NOT EXISTS platform_access.terminal_activations (
 code_hash text PRIMARY KEY CHECK (length(code_hash)=64),
 company_id uuid NOT NULL,
 branch_id uuid NOT NULL,
 terminal_id uuid NOT NULL REFERENCES platform_access.pos_terminals("Id"),
 expected_hash text NOT NULL,
 created_by uuid NOT NULL,
 created_at timestamptz NOT NULL,
 expires_at timestamptz NOT NULL,
 revoked_at timestamptz NULL,
 installation_id uuid NULL,
 proof_hash text NULL,
 claimed_at timestamptz NULL,
 protected_credential text NULL,
 credential_hash text NULL,
 CHECK ((claimed_at IS NULL AND installation_id IS NULL AND proof_hash IS NULL AND protected_credential IS NULL AND credential_hash IS NULL)
 OR (claimed_at IS NOT NULL AND installation_id IS NOT NULL AND proof_hash IS NOT NULL AND protected_credential IS NOT NULL AND credential_hash IS NOT NULL))
);
CREATE INDEX IF NOT EXISTS ix_terminal_activations_terminal ON platform_access.terminal_activations(terminal_id);
REVOKE ALL ON platform_access.terminal_activations FROM PUBLIC;
