const API_BASE_URL = 'http://localhost:5259'

async function handleResponse(response) {
    if (response.status === 204) {
        return null
    }

    const data = await response.json().catch(() => null)

    if (!response.ok) {
        throw {
            statusCode: response.status,
            error: data?.error || 'Error',
            message: data?.message || 'Something went wrong',
        }
    }

    return data
}

export async function getLitters(breederId, { status, pageNumber = 1, pageSize = 10 } = {}) {
    const params = new URLSearchParams()
    if (status) params.set('status', status)
    params.set('pageNumber', pageNumber)
    params.set('pageSize', pageSize)

    const response = await fetch(`${API_BASE_URL}/api/litters?${params.toString()}`, {
        method: 'GET',
        headers: {
            'X-Breeder-Id': breederId,
        },
    })

    return handleResponse(response)
}

export async function publishLitter(breederId, litterId) {
    const response = await fetch(`${API_BASE_URL}/api/litters/${litterId}/publish`, {
        method: 'POST',
        headers: {
            'X-Breeder-Id': breederId,
        },
    })

    return handleResponse(response)
}