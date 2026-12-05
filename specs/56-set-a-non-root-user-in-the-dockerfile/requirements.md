# Requirements

- REQ-1 (ubiquitous): The Communities image shall run its main process with a uid that is not 0 when you start it with plain docker run and no --user.
- REQ-2 (event): When the Communities image starts alone without root, the Communities image shall answer 200 on its health endpoint.
- REQ-3 (event): When the e2e suite of this repo runs against the stack, the Communities image shall answer 200 on /api/health through the gateway.
