# ADR 0004: Use signed direct image uploads with private quarantine

- **Status:** Accepted
- **Date:** 2026-10-31
- **Approved by:** Product owner

## Context

Images can consume API memory/bandwidth and carry malicious or misleading bytes/metadata. Weak mobile networks need resumable/retryable transfer and compressed variants. Client-declared MIME type and extension cannot be trusted.

## Decision

The API issues short-lived, purpose-bound, size-bound signed upload grants to server-generated random quarantine keys in S3-compatible private storage. Clients upload directly and finalize by asset ID. A worker reads actual bytes, enforces type/byte/pixel/decompression limits, safely decodes and re-encodes approved raster formats, strips metadata, creates thumbnails, and marks the asset Ready. Only Ready assets can attach to authorized resources.

MVP rejects SVG, archives, executables, and user-generated video. Failed/orphaned objects expire automatically. Private verification evidence uses a separate purpose/access path.

## Consequences

### Positive

- Large transfer bypasses API instances.
- Unvalidated data cannot become public content.
- Consistent thumbnails and stripped metadata improve privacy/data use.
- Purpose/ownership checks prevent arbitrary object attachment.

### Negative

- Upload has asynchronous states and cleanup work.
- Direct storage CORS/signing and processing need careful tests.
- Clients must handle Processing/Failed and uncertain networks.

## Rejected alternatives

- **Proxy every upload through API:** simpler state but increases API bandwidth/memory and failure coupling.
- **Public upload bucket:** exposes unvalidated content and enumeration risk.
- **Trust client compression/MIME:** clients are untrusted and formats can be deceptive.
- **Video in MVP:** storage, transcoding, moderation, accessibility, and data cost are disproportionate.

## Required tests

Expired/reused grant, wrong bytes/MIME, oversized dimensions, decompression bomb, arbitrary key/finalize, ownership mismatch, duplicate finalize, metadata removal, failed cleanup, and attachment before Ready.