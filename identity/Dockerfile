# Optimized Keycloak with the Fancy3DBay realm baked in. Environment specifics (database, host name,
# web URL, admin account) arrive as environment variables at run time.
ARG KEYCLOAK_VERSION=26.4

FROM quay.io/keycloak/keycloak:${KEYCLOAK_VERSION} AS builder
# Build-time options must match the run-time ones for `start --optimized`.
# One instance only, so local caches replace the clustered ones (no JGroups discovery, no stale members after restarts).
ENV KC_DB=postgres \
    KC_HEALTH_ENABLED=true \
    KC_CACHE=local
COPY fancy3dbay-realm.json /opt/keycloak/data/import/fancy3dbay-realm.json
RUN /opt/keycloak/bin/kc.sh build

FROM quay.io/keycloak/keycloak:${KEYCLOAK_VERSION}
COPY --from=builder /opt/keycloak/ /opt/keycloak/

EXPOSE 8080 9000
ENTRYPOINT ["/opt/keycloak/bin/kc.sh"]
CMD ["start", "--optimized", "--import-realm"]
