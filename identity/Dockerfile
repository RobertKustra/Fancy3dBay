# Optimized Keycloak with the Fancy3DBay realm baked in. Environment specifics (database, host name,
# web URL, admin account) arrive as environment variables at run time.
ARG KEYCLOAK_VERSION=26.8

FROM quay.io/keycloak/keycloak:${KEYCLOAK_VERSION} AS builder
# Build-time options must match the run-time ones for `start --optimized`.
ENV KC_DB=postgres \
    KC_HEALTH_ENABLED=true
COPY fancy3dbay-realm.json /opt/keycloak/data/import/fancy3dbay-realm.json
RUN /opt/keycloak/bin/kc.sh build

FROM quay.io/keycloak/keycloak:${KEYCLOAK_VERSION}
COPY --from=builder /opt/keycloak/ /opt/keycloak/

EXPOSE 8080 9000
ENTRYPOINT ["/opt/keycloak/bin/kc.sh"]
CMD ["start", "--optimized", "--import-realm"]
