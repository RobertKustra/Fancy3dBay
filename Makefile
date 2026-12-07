DOTNET_IMAGE ?= mcr.microsoft.com/dotnet/sdk:10.0
NODE_IMAGE   ?= node:24-alpine
USER_FLAGS   := -u $(shell id -u):$(shell id -g) -e HOME=/tmp -e npm_config_cache=/tmp/.npm

.PHONY: api-test web-test api-image web-image

# Tools run in containers so no local .NET or Node install is needed.
api-test:
	docker run --rm $(USER_FLAGS) -e DOTNET_NOLOGO=1 -v "$(CURDIR)/apps/3d-printer-api:/work" -w /work $(DOTNET_IMAGE) \
		sh -c 'dotnet build Fancy3DBay.slnx -warnaserror && dotnet test --solution Fancy3DBay.slnx --no-build'

web-test:
	docker run --rm $(USER_FLAGS) -v "$(CURDIR)/apps/3d-printer-web:/work" -w /work $(NODE_IMAGE) \
		sh -c 'npm ci && npm run lint && npm run build && npm test'

api-image:
	docker build -t fancy3dbay-api:dev apps/3d-printer-api

web-image:
	docker build -t fancy3dbay-web:dev apps/3d-printer-web
