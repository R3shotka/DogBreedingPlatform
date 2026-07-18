import { useState, useEffect } from 'react'
import { getLitters, publishLitter } from '../api'

const STATUS_OPTIONS = ['All', 'Draft', 'Submitted', 'Approved', 'Published']
const GUID_REGEX = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

function LitterList({ breederId, onFeedback }) {
    const [litters, setLitters] = useState([])
    const [status, setStatus] = useState('All')
    const [currentPage, setCurrentPage] = useState(1)
    const [totalPages, setTotalPages] = useState(1)
    const [loading, setLoading] = useState(false)
    const [error, setError] = useState(null)
    const [publishingId, setPublishingId] = useState(null)
    const [refreshTrigger, setRefreshTrigger] = useState(0)

    const isValidBreederId = GUID_REGEX.test(breederId)

    useEffect(() => {
        setCurrentPage(1)
    }, [status])

    useEffect(() => {
        if (!breederId) {
            setLitters([])
            setTotalPages(1)
            setError(null)
            return
        }

        if (!isValidBreederId) {
            setLitters([])
            setTotalPages(1)
            setError({ message: 'Breeder Id must be a valid GUID' })
            return
        }

        let cancelled = false
        setLoading(true)
        setError(null)

        getLitters(breederId, {
            status: status === 'All' ? undefined : status,
            pageNumber: currentPage,
        })
            .then((data) => {
                if (!cancelled) {
                    setLitters(data.items)
                    setTotalPages(data.totalPages || 1)
                }
            })
            .catch((err) => {
                if (!cancelled) {
                    setError(err)
                    setLitters([])
                    setTotalPages(1)
                }
            })
            .finally(() => {
                if (!cancelled) setLoading(false)
            })

        return () => {
            cancelled = true
        }
    }, [breederId, status, currentPage, refreshTrigger])

    async function handlePublish(litterId) {
        if (!isValidBreederId) {
            onFeedback({ type: 'error', message: 'Please enter a valid Breeder Id' })
            return
        }

        setPublishingId(litterId)
        try {
            await publishLitter(breederId, litterId)
            onFeedback({ type: 'success', message: 'Published successfully' })
            setRefreshTrigger((n) => n + 1)
        } catch (err) {
            onFeedback({ type: 'error', message: err.message })
        } finally {
            setPublishingId(null)
        }
    }

    return (
        <div className="litter-panel">
            <div className="litter-toolbar">
                <label htmlFor="status-filter">Filter by Status</label>
                <select
                    id="status-filter"
                    value={status}
                    onChange={(e) => setStatus(e.target.value)}
                >
                    {STATUS_OPTIONS.map((s) => (
                        <option key={s} value={s}>{s}</option>
                    ))}
                </select>
            </div>

            {loading && <p className="hint-text">Loading...</p>}
            {error && <p className="hint-text" style={{ color: 'var(--color-error-text)' }}>{error.message}</p>}
            {!breederId && <p className="hint-text">Enter a Breeder Id above to load litters.</p>}

            {!loading && !error && breederId && isValidBreederId && (
                <>
                    <table className="litter-table">
                        <thead>
                            <tr>
                                <th>Id</th>
                                <th>Status</th>
                                <th>Created At</th>
                                <th>Action</th>
                            </tr>
                        </thead>
                        <tbody>
                            {litters.map((litter) => (
                                <tr key={litter.id}>
                                    <td className="litter-id">{litter.id.slice(0, 8)}...</td>
                                    <td>
                                        <span className={`status-badge ${litter.status.toLowerCase()}`}>
                                            {litter.status}
                                        </span>
                                    </td>
                                    <td>{new Date(litter.createdAt).toLocaleDateString()}</td>
                                    <td>
                                        {litter.status === 'Approved' && (
                                            <button
                                                className="btn-primary"
                                                onClick={() => handlePublish(litter.id)}
                                                disabled={publishingId === litter.id}
                                            >
                                                {publishingId === litter.id ? 'Publishing...' : 'Publish'}
                                            </button>
                                        )}
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>

                    <div className="pagination">
                        <button
                            className="btn-secondary"
                            onClick={() => setCurrentPage((p) => p - 1)}
                            disabled={currentPage <= 1}
                        >
                            Prev
                        </button>
                        <span>Page {currentPage} of {totalPages}</span>
                        <button
                            className="btn-secondary"
                            onClick={() => setCurrentPage((p) => p + 1)}
                            disabled={currentPage >= totalPages}
                        >
                            Next
                        </button>
                    </div>
                </>
            )}
        </div>
    )
}

export default LitterList