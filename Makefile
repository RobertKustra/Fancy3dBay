DOTNET_IMAGE ?= mcr.microsoft.com/dotnet/sdk:10.0
NODE_IMAGE   ?= node:24-alpine
USER_FLAGS   := -u $(shell id -u):$(shell id -g) -e HOME=/tmp -e npm_config_cache=/tmp/.npm

# Testcontainers starts PostgreSQL through the host Docker daemon, reached via its socket.
DOCKER_SOCK       ?= /var/run/docker.sock
TESTCONTAINERS_FLAGS := --group-add $(shell stat -c %g $(DOCKER_SOCK)) -v $(DOCKER_SOCK):/var/run/docker.sock \
	--add-host host.docker.internal:host-gateway -e TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal

.PHONY: api-test api-openapi web-api-client api-client web-test api-image api-migrations-image web-image keycloak-image keycloak-dev

# Tools run in containers so no local .NET or Node install is needed.
api-test:
	docker run --rm $(USER_FLAGS) $(TESTCONTAINERS_FLAGS) -e DOTNET_NOLOGO=1 -v "$(CURDIR):/work" -w /work/apps/3d-printer-api $(DOTNET_IMAGE) \
		sh -c 'dotnet build Fancy3DBay.slnx -warnaserror && dotnet test --solution Fancy3DBay.slnx --no-build'

web-test:
	docker run --rm $(USER_FLAGS) -v "$(CURDIR)/apps/3d-printer-web:/work" -w /work $(NODE_IMAGE) \
		sh -c 'npm ci && npm run lint && npm run build && npm test'

# Rewrites the OpenAPI document the web app generates its client from; rerun after changing API endpoints or DTOs.
api-openapi:
	docker run --rm $(USER_FLAGS) $(TESTCONTAINERS_FLAGS) -e DOTNET_NOLOGO=1 -e UPDATE_OPENAPI=1 -v "$(CURDIR):/work" -w /work/apps/3d-printer-api $(DOTNET_IMAGE) \
		sh -c 'dotnet build Fancy3DBay.slnx -warnaserror && dotnet test --project tests/Fancy3DBay.Api.Tests --no-build --filter-class Fancy3DBay.Api.Tests.OpenApiContractTests'

# Regenerates the TypeScript API types from the OpenAPI document (uses TypeScript 5 in an isolated npx run).
web-api-client:
	docker run --rm $(USER_FLAGS) -v "$(CURDIR)/apps/3d-printer-web:/work" -w /work $(NODE_IMAGE) npm run generate:api

# Run after changing API endpoints or DTOs, then commit the changed files under apps/3d-printer-web/src/api.
api-client: api-openapi web-api-client

api-image:
	docker build -t fancy3dbay-api:dev apps/3d-printer-api

api-migrations-image:
	docker build --target migrations -t fancy3dbay-api-migrations:dev apps/3d-printer-api

web-image:
	docker build -t fancy3dbay-web:dev apps/3d-printer-web

# Keycloak with the realm baked in; environment values come from variables at run time.
keycloak-image:
	docker build -t fancy3dbay-keycloak:dev identity

# Local Keycloak with the shipped realm on http://localhost:8081 (admin/admin); data is lost on exit.
# The imported operator is operator@fancy3dbay.local / operator and must change the password on first login.
keycloak-dev:
	docker run --rm --name fancy3dbay-keycloak -p 8081:8080 \
		-e KC_BOOTSTRAP_ADMIN_USERNAME=admin -e KC_BOOTSTRAP_ADMIN_PASSWORD=admin \
		-e OPERATOR_PASSWORD=operator \
		-v "$(CURDIR)/identity:/opt/keycloak/data/import:ro" \
		quay.io/keycloak/keycloak:26.8 start-dev --import-realm
